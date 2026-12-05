namespace CheckModel.Tests;

using Umpire.CheckModel;

public sealed class ArchitectureShapeTests {
    [Test]
    public void A_placed_type_has_one_binding_with_the_files_that_placed_it() {
        using var temp = new TempState();

        var app = temp.Load(Samples.Layers,
            Samples.File("Ui/Screen.cs", Samples.Type("Screen")), Samples.File("Ui/Screen.Part.cs", Samples.Type("Screen")));

        var binding = app.Map.Bindings.Single();
        Assert.Multiple(() => {
            Assert.That(binding.Part.Name, Is.EqualTo("Ui"));
            Assert.That(binding.Paths.Select(Path.GetFileName), Is.EquivalentTo(new[] { "Screen.cs", "Screen.Part.cs" }));
            Assert.That(app.Map.Instances.Select(i => i.Path), Is.EqualTo(new[] { "Ui" }));
        });
    }

    [Test]
    public void A_partial_type_with_parts_in_two_instances_is_a_finding() {
        using var temp = new TempState();
        var report = new Report();
        var app = temp.Load(Samples.Layers,
            Samples.File("Ui/Screen.cs", Samples.Type("Screen")), Samples.File("Data/Screen.Part.cs", Samples.Type("Screen")));

        LocationCheck.Run(app, app.Types, report);

        Assert.That(report.Findings.Where(f => f.Code == RuleCodes.SplitType).Select(f => f.Text),
            Is.EqualTo(new[] { "Screen has parts in two instances: Data and Ui. Move the parts to one instance." }));
    }

    [Test]
    public void A_part_at_the_root_of_the_block_names_the_root_instance() {
        using var temp = new TempState();
        var report = new Report();
        var app = temp.Load(Samples.Layers, Samples.File("Ui/Screen.cs", Samples.Type("Screen")));
        app.Types[0].SplitInstances = ["", "Ui"];

        LocationCheck.Run(app, app.Types, report);

        Assert.That(report.Findings.Where(f => f.Code == RuleCodes.SplitType).Select(f => f.Text),
            Is.EqualTo(new[] { "Screen has parts in two instances: the block root and Ui. Move the parts to one instance." }));
    }

    [Test]
    public void The_place_problem_of_each_file_of_a_type_stays_once() {
        using var temp = new TempState();
        var type = temp.Load(Samples.Layers, Samples.File("Ui/Screen.cs", Samples.Type("Screen"))).Types[0];

        type.AddPlaceProblem("First file.");
        type.AddPlaceProblem("Second file.");
        type.AddPlaceProblem("First file.");

        Assert.That(type.PlaceProblem, Is.EqualTo("First file. Second file."));
    }

    [TestCase("../Other/Screen.Part.cs")]
    [TestCase("Draft/Screen.Part.cs")]
    [TestCase("Inner/Screen.Part.cs")]
    public void A_part_outside_the_block_in_an_ignored_folder_or_in_an_inner_block_does_not_count(string other) {
        var input = new StateInput("") { IgnoredFolders = ["Draft"], InnerBlocks = ["Inner"] };

        Assert.That(SplitTexts(input, "Ui/Screen.cs", other), Is.Empty);
    }

    [Test]
    public void A_partial_type_with_all_parts_in_one_instance_is_not_a_finding() {
        using var temp = new TempState();
        var report = new Report();
        var app = temp.Load(Samples.Layers,
            Samples.File("Ui/Screen.cs", Samples.Type("Screen")), Samples.File("Ui/Screen.Part.cs", Samples.Type("Screen")));

        LocationCheck.Run(app, app.Types, report);

        Assert.That(report.Findings.Where(f => f.Code == RuleCodes.SplitType), Is.Empty);
    }

    [Test]
    public void Two_parts_in_one_folder_are_two_instances() {
        var parts = Samples.Parts(Samples.Layers with { Parts = [Samples.Part(Samples.Ui, "Ui", Samples.Part(Samples.Data, null!))] });
        var bindings = new[] { new TypeBinding(parts[0], Samples.Name("Screen"), []), new TypeBinding(parts[1], Samples.Name("Record"), []) };

        var map = new Map(bindings, name => new Placement(bindings.Single(b => b.Type == name).Part, new Dictionary<string, string>(), "Sample"));

        Assert.Multiple(() => {
            Assert.That(parts[1].Path, Is.EqualTo(parts[0].Path));
            Assert.That(map.Instances.Select(i => i.Part), Is.EqualTo(parts));
        });
    }

    [Test]
    public void A_generated_part_of_a_partial_type_does_not_count() {
        using var temp = new TempState();
        var report = new Report();
        var generated = Samples.File("Data/Screen.g.cs", Samples.Type("Screen")) with { IsGenerated = true };
        var app = temp.Load(Samples.Layers, Samples.File("Ui/Screen.cs", Samples.Type("Screen")), generated);

        LocationCheck.Run(app, app.Types, report);

        Assert.That(report.Findings.Where(f => f.Code == RuleCodes.SplitType), Is.Empty);
    }

    [Test]
    public void The_local_entry_of_a_type_wins_over_an_outside_entry_and_takes_no_value_from_it() {
        using var temp = new TempState();
        var outside = WithBase("Base") with { Content = WithBase("Base").Content with { Bases = [Samples.Name("Screen"), Samples.Name("Base")] } };
        temp.Save(Samples.Layers, Samples.File("Ui/Screen.cs", Samples.Type("Screen")));

        var app = temp.Load(new StateInput(temp.Block) { Libraries = [ProjectFacts.Of("Other", []) with { Externals = [outside] }] });

        var merged = app.MergedTypes.Single(t => t.Name == Samples.Name("Screen"));
        Assert.Multiple(() => {
            Assert.That(merged.Data, Is.EqualTo(MergedData.Files));
            Assert.That(merged.Base, Is.Null);
            Assert.That(merged.Bases, Is.EqualTo(Samples.Type("Screen").Content.Bases));
        });
    }

    [Test]
    public void Two_outside_entries_of_one_type_merge_their_values() {
        var withBase = ProjectFacts.Of("First", []) with { Externals = [WithBase("Base")] };
        var withBases = ProjectFacts.Of("Second", []) with {
            Externals = [Samples.Type("Screen") with { Content = Samples.Type("Screen").Content with { Bases = [Samples.Name("Screen"), Samples.Name("IScreen")] } }],
        };

        var merged = TypeMerge.Of([LoadedFacts.Of(".", withBase), LoadedFacts.Of(".", withBases)], null).Types.Single();

        Assert.Multiple(() => {
            Assert.That(merged.Data, Is.EqualTo(MergedData.Relations));
            Assert.That(merged.Base, Is.EqualTo(Samples.Name("Base")));
            Assert.That(merged.Bases, Is.EquivalentTo(new[] { Samples.Name("Screen"), Samples.Name("IScreen") }));
        });
    }

    [Test]
    public void An_old_base_in_an_outside_entry_is_an_old_facts_finding_and_the_local_base_wins() {
        using var temp = new TempState();
        var report = new Report();
        temp.Save(Samples.Layers, Samples.File("Ui/Screen.cs", WithBase("NewBase")));
        var other = ProjectFacts.Of("Other", []) with { Externals = [WithBase("OldBase")] };

        var app = temp.Load(new StateInput(temp.Block) { Libraries = [other] });
        DataCheck.Run(app, report);

        Assert.Multiple(() => {
            Assert.That(app.MergedTypes.Single(t => t.Name == Samples.Name("Screen")).Base, Is.EqualTo(Samples.Name("NewBase")));
            Assert.That(report.Findings.Where(f => f.Code == DataCodes.OldFacts).Select(f => f.Text), Has.One.Contains(
                "have two base types: Sample.NewBase in Sample (").And.One.Contains("and Sample.OldBase in Other. The check uses Sample.NewBase."));
        });
    }

    [Test]
    public void Two_old_bases_in_outside_entries_are_an_old_facts_finding_and_do_not_stop_the_load() {
        var first = ProjectFacts.Of("First", []) with { Externals = [WithBase("OldBase")] };
        var second = ProjectFacts.Of("Second", []) with { Externals = [WithBase("NewBase")] };

        var merged = TypeMerge.Of([LoadedFacts.Of(".", first), LoadedFacts.Of(".", second)], null);

        Assert.That(merged.Conflicts.Single(), Is.EqualTo(new BaseConflict(Samples.Name("Screen"), Samples.Name("OldBase"), "First", Samples.Name("NewBase"), "Second")));
    }

    [Test]
    public void The_chains_read_the_facts_of_the_definition_project_that_an_own_project_references() {
        using var temp = new TempState();
        temp.Save(Samples.Layers);
        temp.State.Save(ProjectFacts.Of("Sample", [Samples.File("Ui/Screen.cs", Samples.Type("Screen"))]) with {
            References = [new ProjectReference(SampleState.DefinitionProject)],
        });

        var app = temp.Load();

        Assert.That(app.NoFacts, Is.Empty);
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

        Assert.That(app.Types.Select(t => t.Project).Distinct().Order(), Is.EqualTo(new[] { "Pack.Definition", "Sample" }));

        ProjectFacts Inner(string project, string folder, string type) =>
            ProjectFacts.Of(project, [Samples.File(type + ".cs", Samples.Type(type))]) with {
                Root = Path.Combine([temp.Block, "Packs", "Pack", .. folder.Split('/')]),
            };
    }

    [Test]
    public void The_definition_keeps_a_required_type_as_written_and_the_load_adds_its_count() {
        using var temp = new TempState();
        var required = Samples.Layers with {
            Parts = [Samples.Layers.Parts[0] with { Types = [Samples.Name("IScreen")], Options = Samples.Deny with { Required = true } }, Samples.Layers.Parts[1]],
        };

        var app = temp.Load(required);

        Assert.Multiple(() => {
            Assert.That(app.Inputs.Definition.Rules.Where(r => r.Verb is CountVerb or CountTypesVerb), Is.Empty);
            Assert.That(CountHandler.Required(app.Selector, app.Parts).Select(c => c.Counted.Type), Is.EqualTo(new[] { Samples.Name("IScreen") }));
        });
    }

    static IReadOnlyList<string> SplitTexts(StateInput input, params string[] files) {
        using var temp = new TempState();
        var report = new Report();
        temp.Save(Samples.Layers, [.. files.Select(file => Samples.File(file, Samples.Type("Screen")))]);
        var app = temp.Load(input with { Block = temp.Block });

        LocationCheck.Run(app, app.Types, report);

        return [.. report.Findings.Where(f => f.Code == RuleCodes.SplitType).Select(f => f.Text)];
    }

    static TypeFacts WithBase(string name) => Samples.Type("Screen") with {
        Content = Samples.Type("Screen").Content with { Base = new TypeShape("Sample." + name, [Samples.Name(name)]) },
    };
}
