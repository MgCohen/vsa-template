namespace CheckModel.Tests;

using Umpire.CheckModel;

public sealed class RuleTests {
    [Test]
    public void The_model_module_runs_the_checks_in_a_fixed_order() =>
        Assert.That(Model.ModelModule.Checks, Is.EqualTo(new[] {
            typeof(DataCheck), typeof(LocationCheck), typeof(ContentCheck), typeof(AreCheck), typeof(ReferenceCheck),
            typeof(BlockPlaceCheck),
        }));

    [Test]
    public void The_block_place_check_takes_its_folders_from_the_given_data_and_reads_no_folder() {
        using var temp = new TempState();
        var place = Samples.Part(Samples.Concept("Pack"), "Packs") with { IsGroup = true, IsBlockPlace = true };
        var app = temp.Load(Samples.Layers with { Parts = [.. Samples.Layers.Parts, place] });
        var pattern = BlockPlaceCheck.Patterns(app).Single();
        var folders = new Umpire.Architecture.BlockFolders([new Umpire.Architecture.PlaceFolder(pattern, "Packs/Ghost", true)]);

        var report = Report.Of(app);
        new BlockPlaceCheck(new GivenFolders(folders)).Check(app, report);

        Assert.That(Directory.Exists(Path.Combine(temp.Block, "Packs")), Is.False);
        Assert.That(report.Findings.Select(f => (f.Code, f.File)),
            Is.EqualTo(new[] { (RuleCodes.EmptyBlockPlace, (string?)Path.Combine(temp.Block, "Packs", "Ghost")) }));
    }

    [Test]
    [Ignore("T3 PR 1: the facts have no lines (K11); the check finds a line in the source file, and this test has no file (F3). See docs/t3-findings.md.")]
    public void A_use_that_no_rule_allows_is_a_finding_at_the_line_of_the_use() {
        using var temp = new TempState();
        var app = temp.Load(Samples.Layers,
            Samples.File("Ui/Screen.cs", Samples.Type("Screen")),
            Samples.File("Data/Store.cs", Samples.Type("Store", Samples.Use("Screen", 12))));

        var report = Report.Of(app);
        new ReferenceCheck().Check(app, report);

        var file = Path.Combine(temp.Block, "Data", "Store.cs");
        Assert.That(report.Lines, Is.EqualTo(new[] {
            $"{file}(12,9): error UMP020101: Store in Data (Data) uses Screen in Ui (Ui): no rule allows it "
            + "(DefaultPermission = Deny). Remove the use, or change the rule in Rules.",
        }));
    }

    [Test]
    public void A_finding_names_the_type_that_it_is_about() {
        using var temp = new TempState();
        var app = temp.Load(Samples.Layers,
            Samples.File("Ui/Screen.cs", Samples.Type("Screen")),
            Samples.File("Data/Store.cs", Samples.Type("Store", Samples.Use("Screen", 12))));

        var report = Report.Of(app);
        new ReferenceCheck().Check(app, report);

        Assert.That(report.Findings.Select(f => f.Type), Is.EqualTo(new[] { app.Find(Samples.Name("Store"))!.Name }));
    }

    [Test]
    public void Each_rule_code_has_one_check_and_its_own_title() {
        var codes = StateHelpers.ModelChecks.All.SelectMany(check => check.Codes).ToList();

        Assert.Multiple(() => {
            Assert.That(codes.Select(c => c.Id).Except([DataCodes.NoFacts, DataCodes.OldFacts]), Is.EquivalentTo(RuleCodes.All));
            Assert.That(codes.Select(c => c.Id), Is.Unique);
            Assert.That(codes.Select(c => c.Title), Is.Unique);
        });
    }

    [Test]
    public void A_type_in_a_folder_with_no_part_is_a_finding() {
        using var temp = new TempState();
        var app = temp.Load(Samples.Layers, Samples.File("Tools/Clock.cs", Samples.Type("Clock")));

        var report = Report.Of(app);
        new LocationCheck().Check(app, report);

        Assert.That(report.Findings.Single().Code, Is.EqualTo("UMP020202"));
    }

    [Test]
    public void A_severity_of_the_block_replaces_the_severity_of_the_rule() {
        using var temp = new TempState();
        temp.Save(Samples.Layers, Samples.File("Tools/Clock.cs", Samples.Type("Clock")));
        var app = temp.Load(new StateInput(temp.Block) {
            Config = CheckConfig.Of(CheckMode.Error) with { Severities = new Dictionary<string, string> { ["UMP020202"] = "warning" } },
        });

        var report = Report.Of(app);
        new LocationCheck().Check(app, report);

        Assert.That(report.Findings.Single().Severity, Is.EqualTo(Severity.Warning));
    }

    [Test]
    public void A_type_with_no_trait_of_its_part_is_a_finding() {
        using var temp = new TempState();
        var isStatic = new Trait(TraitKind.Static, []);
        var definition = Samples.Layers with {
            Traits = [new TraitRule([Samples.Entry(Samples.Ui)], [0], isStatic)],
        };
        var app = temp.Load(definition, Samples.File("Ui/Screen.cs", Samples.Type("Screen")));

        var report = Report.Of(app);
        new AreCheck().Check(app, report);

        Assert.That(report.Findings.Single().Text, Does.Contain("it is not static, so it breaks the rule \"Ui types are static\""));
    }

    [Test]
    public void The_immutable_trait_reads_a_nested_type_and_names_the_members() {
        using var temp = new TempState();
        var definition = Samples.Layers with {
            Traits = [new TraitRule([Samples.Entry(Samples.Ui)], [0], new Trait(TraitKind.Immutable, []))],
        };
        var plain = Samples.Type("Screen+Part");
        var nested = plain with {
            Location = plain.Location with { DeclaringType = "Sample.Screen" },
            Content = plain.Content with { MutableMembers = ["first", "Second"] },
        };
        var app = temp.Load(definition, Samples.File("Ui/Screen.cs", Samples.Type("Screen"), nested));

        var report = Report.Of(app);
        new AreCheck().Check(app, report);

        Assert.That(report.Findings.Single().Text, Does.Contain("Part is in Ui (Ui), but it is not immutable (first, Second can change)"));
    }

    [Test]
    public void A_report_with_findings_succeeded_and_a_failed_report_has_a_reason() {
        var found = new Report();
        found.Add(new Finding("UMP020101", Severity.Error, "text"));
        var failed = new Report();
        failed.Fail("the definition is missing");

        Assert.Multiple(() => {
            Assert.That(found.Succeeded, Is.True);
            Assert.That(failed.Succeeded, Is.False);
            Assert.That(failed.Reason, Is.EqualTo("the definition is missing"));
        });
    }

    sealed class GivenFolders(Umpire.Architecture.BlockFolders folders) : IBlockFolders {
        public Umpire.Architecture.BlockFolders Read(string block, IReadOnlyList<string> patterns) => folders;
    }
}
