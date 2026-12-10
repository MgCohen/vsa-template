namespace CheckModel.Tests;

using Umpire.Architecture;
using Umpire.CheckModel;

public sealed class ArchitectureShapeTests {
    [Test]
    public void A_placed_type_has_one_instance_with_the_files_that_placed_it() {
        using var temp = new TempState();

        var app = temp.Load(Samples.Layers,
            Samples.File("Ui/Screen.cs", Samples.Type("Screen")), Samples.File("Ui/Screen.Part.cs", Samples.Type("Screen")));

        var instance = app.Model.Types.Select(t => app.Model.Map.Of(t.Ref)).OfType<Instance>().Single();
        Assert.Multiple(() => {
            Assert.That(instance.Part.Name, Is.EqualTo("Ui"));
            Assert.That(instance.Files.Select(Path.GetFileName), Is.EquivalentTo(new[] { "Screen.cs", "Screen.Part.cs" }));
            Assert.That(instance.Path, Is.EqualTo("Ui"));
        });
    }

    [Test]
    public void The_local_entry_of_a_type_wins_over_an_outside_entry_and_takes_no_value_from_it() {
        using var temp = new TempState();
        var local = FactsRows.Of("Sample", [Samples.File("Ui/Screen.cs", Samples.Type("Screen"))]);
        var other = Outside("Other", OutsideWithBase("Base"));

        var merged = TypeMerge.Of([LoadedFacts.Of(".", local), LoadedFacts.Of(".", other)], null).Types
            .Single(t => t.Name == Samples.Name("Screen"));
        Assert.Multiple(() => {
            Assert.That(merged.Data, Is.EqualTo(MergedData.Files));
            Assert.That(merged.Base, Is.Null);
            Assert.That(merged.Bases, Is.EqualTo(new[] { Samples.Name("Screen") }));
        });
    }

    [Test]
    public void Two_outside_entries_of_one_type_merge_their_values() {
        var withBase = Outside("First", OutsideWithBase("Base"));
        var withBases = Outside("Second", OutsideRow(new Relation(RelationKind.Implements, Samples.Ref("IScreen"), [])));

        var merged = TypeMerge.Of([LoadedFacts.Of(".", withBase), LoadedFacts.Of(".", withBases)], null).Types.Single();

        Assert.Multiple(() => {
            Assert.That(merged.Data, Is.EqualTo(MergedData.Relations));
            Assert.That(merged.Base, Is.EqualTo(Samples.Name("Base")));
            Assert.That(merged.Bases, Is.EquivalentTo(new[] { Samples.Name("Screen"), Samples.Name("Base"), Samples.Name("IScreen") }));
        });
    }

    [Test]
    public void An_old_base_in_an_outside_entry_is_an_old_facts_finding_and_the_local_base_wins() {
        using var temp = new TempState();
        temp.Save(Samples.Layers, Samples.File("Ui/Screen.cs", WithBase("NewBase")));
        var other = Outside("Other", OutsideWithBase("OldBase"));

        var app = temp.Load(new StateInput(temp.Block) { Libraries = [other] });
        var report = Report.Of(app);
        new DataCheck().Check(app, report);

        Assert.That(report.Findings.Where(f => f.Code == DataCodes.OldFacts).Select(f => f.Message), Has.One.Contains(
            "have two base types: Sample.NewBase in Sample (").And.One.Contains("and Sample.OldBase in Other. The check uses Sample.NewBase."));
    }

    [Test]
    public void A_definition_file_of_version_9_is_not_used_and_gives_an_other_version_finding() {
        using var temp = new TempState();
        temp.Save(Samples.Layers, Samples.File("Ui/Screen.cs", Samples.Type("Screen")));
        var old = Path.Combine(temp.State.Layout.Definitions, "Old.Layers.definition.json");
        File.WriteAllText(old, "{\"id\": \"Old.Layers\", \"data\": {\"version\": 9, \"name\": 0}}\n");

        var app = temp.Load();
        var report = Report.Of(app);
        new DataCheck().Check(app, report);

        var finding = report.Findings.Single(f => f.Code == DataCodes.OtherVersion);
        Assert.Multiple(() => {
            Assert.That(temp.State.Files.Definitions.Select(d => d.Name), Is.EqualTo(new[] { TempState.Definition }));
            Assert.That(finding.File, Is.EqualTo(old));
            Assert.That(finding.Message, Does.Contain("has version 9, and the check reads only version 10"));
            Assert.That(report.Findings.Where(f => f.Code != DataCodes.OtherVersion), Is.Empty);
        });
    }

    [Test]
    public void Two_old_bases_in_outside_entries_are_an_old_facts_finding_and_do_not_stop_the_load() {
        var first = Outside("First", OutsideWithBase("OldBase"));
        var second = Outside("Second", OutsideWithBase("NewBase"));

        var merged = TypeMerge.Of([LoadedFacts.Of(".", first), LoadedFacts.Of(".", second)], null);

        Assert.That(merged.Conflicts.Single(), Is.EqualTo(new BaseConflict(Samples.Name("Screen"), Samples.Name("OldBase"), "First", Samples.Name("NewBase"), "Second")));
    }

    [Test]
    public void The_chains_read_the_facts_of_the_definition_project_that_an_own_project_references() {
        using var temp = new TempState();
        temp.Save(Samples.Layers);
        temp.State.Save(FactsRows.Of("Sample", [Samples.File("Ui/Screen.cs", Samples.Type("Screen"))]) with {
            References = [new ProjectReference(SampleState.DefinitionProject)],
        });

        var app = temp.Load();

        Assert.That(app.Trust.NoFacts, Is.Empty);
    }

    [Test]
    public void A_type_of_an_assembly_with_no_facts_keeps_its_framework_chain() {
        using var temp = new TempState();
        temp.Save(Samples.Layers);
        var lib = new TypeRef("Lib.Failure", "Lib");
        var argument = new TypeRef("System.ArgumentException", "System.Runtime");
        var system = new TypeRef("System.SystemException", "System.Runtime");
        var exception = new TypeRef("System.Exception", "System.Runtime");
        temp.State.Save(ProjectFacts.Of("Sample", [], [
            BaseRow(lib, argument),
            BaseRow(argument, system),
            BaseRow(system, exception),
        ]));

        var library = temp.Load().Model.Inputs.Facts.Single(f => f.ProjectFacts.Project == "Lib");

        Assert.That(TypeMerge.Of([library], null).Types.Single(t => t.Name.FullName == lib.FullName).Bases.Select(b => b.FullName),
            Is.EqualTo(new[] { "Lib.Failure", "System.ArgumentException", "System.SystemException", "System.Exception" }));
    }

    [Test]
    public void A_definition_project_below_the_block_is_own_also_when_the_job_does_not_name_it() {
        using var temp = new TempState();
        temp.Save(Samples.Layers, Samples.File("Ui/Screen.cs", Samples.Type("Screen")));
        temp.State.Save(Inner("Pack.Definition", "Definition", "PackDefinition"));
        temp.State.Save(Inner("Pack.Kernel", "Kernel", "PackKernel"));
        temp.State.Save(Inner("Test.Definition", "Tests/Definition", "TestDefinition"));
        temp.State.Save(Inner("Draft.Definition", "Draft/Definition", "DraftDefinition"));

        var app = temp.Load(new StateInput(temp.Block) { Projects = ["Sample"], IgnoredFolders = ["Packs/Pack/Draft"] });

        Assert.That(app.Trust.Own.Select(f => f.ProjectFacts.Project).Order(), Is.EqualTo(new[] { "Pack.Definition", "Sample" }));

        ProjectFacts Inner(string project, string folder, string type) =>
            FactsRows.Of(project, [Samples.File(type + ".cs", Samples.Type(type))]) with {
                Root = Path.Combine([temp.Block, "Packs", "Pack", .. folder.Split('/')]),
            };
    }

    [Test]
    public void The_definition_keeps_a_required_type_as_written() {
        using var temp = new TempState();
        var required = Samples.Layers with {
            Parts = [Samples.Layers.Parts[0] with { Types = [Samples.Name("IScreen")], Options = Samples.Deny with { Presence = Umpire.Architecture.Presence.Required } }, Samples.Layers.Parts[1]],
        };

        var app = temp.Load(required);

        Assert.That(app.Model.Inputs.Definition.Rules.Where(r => r.Verb is CountVerb or CountTypesVerb), Is.Empty);
    }

    static TypeFacts WithBase(string name) => Samples.Type("Screen") with {
        Content = Samples.Type("Screen").Content with { Base = new TypeShape("Sample." + name, [Samples.Name(name)]) },
    };

    static ProjectFacts Outside(string project, params FactsEntry[] types) => ProjectFacts.Of(project, [], types);

    static FactsEntry OutsideWithBase(string name) => OutsideRow(new Relation(RelationKind.Base, Samples.Ref(name), []));

    static FactsEntry BaseRow(TypeRef type, TypeRef parent) =>
        new(type, false, [], FactsTags.None, [new Relation(RelationKind.Base, parent, [])]);

    static FactsEntry OutsideRow(params Relation[] relations) => new(Samples.Ref("Screen"), false, [], FactsTags.None, relations);
}
