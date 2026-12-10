namespace CheckModel.Tests;

using Operations.Domain.Shared;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;
using Api = Umpire.Architecture;

[Parallelizable(ParallelScope.Self)]
public sealed class RuleTests {
    [Test]
    public void The_model_module_runs_the_checks_in_a_fixed_order() =>
        Assert.That(Model.ModelModule.Checks, Is.EqualTo(new[] {
            typeof(DataCheck), typeof(Umpire.CheckModel.AreCheck),
        }));

    [Test]
    public void A_finding_names_the_type_that_it_is_about() {
        using var temp = new TempState();
        var app = temp.Load(Samples.Layers with { Traits = [Samples.Static(Samples.Ui)] },
            Samples.File("Ui/Screen.cs", Samples.Type("Screen")),
            Samples.File("Data/Store.cs", Samples.Type("Store")));

        var report = Report.Of(app);
        new Umpire.CheckModel.AreCheck().Check(app, report);

        Assert.That(report.Findings.Select(f => f.Subject), Is.EqualTo(new[] { Samples.Ref("Screen") }));
    }

    [Test]
    public void A_finding_of_an_are_rule_has_the_rule_the_part_the_instance_and_the_trait() {
        using var temp = new TempState();
        var app = temp.Load(Samples.Layers with { Traits = [Samples.Static(Samples.Ui)] },
            Samples.File("Ui/Screen.cs", Samples.Type("Screen")));

        var report = Report.Of(app);
        new Umpire.CheckModel.AreCheck().Check(app, report);

        var finding = report.Findings.Single();
        var instance = app.Model.Map.Of(Samples.Ref("Screen"))!;
        Assert.Multiple(() => {
            Assert.That(finding.Kind, Is.EqualTo(FindingKind.Rule));
            Assert.That(finding.Rule, Is.EqualTo("Ui types are static"));
            Assert.That(finding.Part, Is.EqualTo(instance.Part.Id));
            Assert.That(finding.Instance, Is.EqualTo(instance.Path));
            Assert.That(finding.Data, Is.EqualTo(new Dictionary<string, string> { [Umpire.CheckModel.AreCheck.TraitKey] = "static" }));
        });
    }

    [Test]
    public void Each_rule_code_has_one_check_and_its_own_title() {
        var codes = StateHelpers.ModelChecks.All.SelectMany(check => check.Codes).ToList();

        Assert.Multiple(() => {
            Assert.That(codes.Select(c => c.Id).Except([DataCodes.NoFacts, DataCodes.OldFacts, DataCodes.SharedFolder, DataCodes.OtherVersion]),
                Is.EquivalentTo(RuleCodes.All));
            Assert.That(codes.Select(c => c.Id), Is.Unique);
            Assert.That(codes.Select(c => c.Title), Is.Unique);
        });
    }

    [Test]
    public void A_severity_of_the_block_replaces_the_severity_of_the_rule() {
        using var temp = new TempState();
        temp.Save(Samples.Layers with { Traits = [Samples.Static(Samples.Ui)] },
            Samples.File("Ui/Screen.cs", Samples.Type("Screen")));
        var app = temp.Load(new StateInput(temp.Block) {
            Config = CheckConfig.Of(ReportMode.Error) with { Severities = new Dictionary<string, string> { [RuleCodes.WrongTrait] = "warning" } },
        });

        var report = Report.Of(app);
        new Umpire.CheckModel.AreCheck().Check(app, report);

        Assert.That(report.Findings.Single().Severity, Is.EqualTo(FindingSeverity.Warning));
    }

    [Test]
    public void A_severity_of_none_in_the_block_turns_a_rule_off() {
        using var temp = new TempState();
        temp.Save(Samples.Layers with { Traits = [Samples.Static(Samples.Ui)] },
            Samples.File("Ui/Screen.cs", Samples.Type("Screen")));
        var app = temp.Load(new StateInput(temp.Block) {
            Config = CheckConfig.Of(ReportMode.Error) with { Severities = new Dictionary<string, string> { [RuleCodes.WrongTrait] = "none" } },
        });

        var report = Report.Of(app);
        new Umpire.CheckModel.AreCheck().Check(app, report);

        Assert.That(report.Findings, Is.Empty);
    }

    [Test]
    public void A_type_with_no_trait_of_its_part_is_a_finding() {
        using var temp = new TempState();
        var isStatic = TagTrait.Of<Umpire.Architecture.TypeTag.Static>();
        var definition = Samples.Layers with {
            Traits = [new TraitRule([Samples.Entry(Samples.Ui)], isStatic)],
        };
        var app = temp.Load(definition, Samples.File("Ui/Screen.cs", Samples.Type("Screen")));

        var report = Report.Of(app);
        new Umpire.CheckModel.AreCheck().Check(app, report);

        Assert.That(report.Findings.Single().Message, Does.Contain("it is not static, so it breaks the rule \"Ui types are static\""));
    }

    [TestCase("static", "it is not static")]
    [TestCase("abstract", "it is not abstract")]
    [TestCase("sealed", null)]
    [TestCase("record", "it is not record")]
    [TestCase("struct", "it is not struct")]
    [TestCase("interface", "it is not interface")]
    [TestCase("enum", "it is not enum")]
    [TestCase("delegate", "it is not delegate")]
    [TestCase("immutable", null)]
    [TestCase("sealed and record", "it is not record")]
    [TestCase("sealed and not record", null)]
    [TestCase("static or enum", "it is not static or enum")]
    [TestCase("static or sealed", null)]
    [TestCase("not sealed", "it is sealed")]
    [TestCase("not immutable", "it is immutable")]
    [TestCase("not abstract", null)]
    public void An_are_rule_reads_the_type_tags_of_a_sealed_class(string rule, string? miss) {
        using var temp = new TempState();
        var definition = Samples.Layers with {
            Traits = [new TraitRule([Samples.Entry(Samples.Ui)], TraitExport.Of(TraitOf(rule)))],
        };
        var app = temp.Load(definition, Samples.File("Ui/Screen.cs", Samples.Type("Screen")));

        var report = Report.Of(app);
        new Umpire.CheckModel.AreCheck().Check(app, report);

        Assert.That(report.Findings.Select(f => f.Message), miss is null
            ? Is.Empty
            : Has.Exactly(1).Contains($"but {miss}, so it breaks the rule \"Ui types are {rule}\""));
    }

    [Test]
    public void The_immutable_trait_reads_a_nested_type_and_names_the_members() {
        using var temp = new TempState();
        var definition = Samples.Layers with {
            Traits = [new TraitRule([Samples.Entry(Samples.Ui)], new NotTrait(TagTrait.Of<Api.TypeTag.Mutable>()))],
        };
        var plain = Samples.Type("Screen+Part");
        var nested = plain with {
            Location = plain.Location with { DeclaringType = "Sample.Screen" },
            Content = plain.Content with { MutableMembers = ["first", "Second"] },
        };
        var app = temp.Load(definition, Samples.File("Ui/Screen.cs", Samples.Type("Screen"), nested));

        var report = Report.Of(app);
        new Umpire.CheckModel.AreCheck().Check(app, report);

        Assert.That(report.Findings.Single().Message, Does.Contain("Part is in Ui (Ui), but it is not immutable (first, Second can change)"));
    }

    [Test]
    public void A_report_with_findings_succeeded_and_a_failed_report_has_a_reason() {
        var found = new Report();
        found.Add(new Finding("UMP020101", FindingSeverity.Error, "text"));
        var failed = new Report();
        failed.Fail("the definition is missing");

        Assert.Multiple(() => {
            Assert.That(found.Succeeded, Is.True);
            Assert.That(failed.Succeeded, Is.False);
            Assert.That(failed.Reason, Is.EqualTo("the definition is missing"));
        });
    }

    static Api.Trait TraitOf(string rule) => rule switch {
        "static" => Api.Trait.Static,
        "abstract" => Api.Trait.Abstract,
        "sealed" => Api.Trait.Sealed,
        "record" => Api.Trait.Record,
        "struct" => Api.Trait.Struct,
        "interface" => Api.Trait.Interface,
        "enum" => Api.Trait.Enum,
        "delegate" => Api.Trait.Delegate,
        "immutable" => Api.Trait.Immutable,
        "sealed and record" => Api.Trait.Sealed & Api.Trait.Record,
        "sealed and not record" => Api.Trait.Sealed & !Api.Trait.Record,
        "static or enum" => Api.Trait.Static | Api.Trait.Enum,
        "static or sealed" => Api.Trait.Static | Api.Trait.Sealed,
        "not sealed" => !Api.Trait.Sealed,
        "not immutable" => !Api.Trait.Immutable,
        _ => !Api.Trait.Abstract,
    };
}
