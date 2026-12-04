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
    public void A_generated_part_of_a_partial_type_does_not_count() {
        using var temp = new TempState();
        var report = new Report();
        var generated = Samples.File("Data/Screen.g.cs", Samples.Type("Screen")) with { IsGenerated = true };
        var app = temp.Load(Samples.Layers, Samples.File("Ui/Screen.cs", Samples.Type("Screen")), generated);

        LocationCheck.Run(app, app.Types, report);

        Assert.That(report.Findings.Where(f => f.Code == RuleCodes.SplitType), Is.Empty);
    }

    [Test]
    public void A_type_in_two_facts_files_is_one_merged_type_with_the_data_of_both() {
        using var temp = new TempState();
        var outside = Samples.Type("Screen") with {
            Content = Samples.Type("Screen").Content with { Base = new TypeShape("Sample.Base", [Samples.Name("Base")]) },
        };
        temp.Save(Samples.Layers, Samples.File("Ui/Screen.cs", Samples.Type("Screen")));

        var app = temp.Load(new StateInput(temp.Block) { Libraries = [Snapshot.Of("Other", []) with { Externals = [outside] }] });

        var merged = app.MergedTypes.Single(t => t.Name == Samples.Name("Screen"));
        Assert.Multiple(() => {
            Assert.That(merged.Data, Is.EqualTo(MergedData.Files));
            Assert.That(merged.Base, Is.EqualTo(Samples.Name("Base")));
        });
    }

    [Test]
    public void Two_base_types_of_one_type_in_two_facts_files_stop_the_load() {
        using var temp = new TempState();
        static TypeFacts WithBase(string name) => Samples.Type("Screen") with {
            Content = Samples.Type("Screen").Content with { Base = new TypeShape("Sample." + name, [Samples.Name(name)]) },
        };
        temp.Save(Samples.Layers, Samples.File("Ui/Screen.cs", WithBase("First")));
        var other = Snapshot.Of("Other", []) with { Externals = [WithBase("Second")] };

        Assert.That(() => temp.Load(new StateInput(temp.Block) { Libraries = [other] }),
            Throws.InvalidOperationException.With.Message.Contains("has two base types in the facts: Sample.First in Sample and Sample.Second in Other"));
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
            Assert.That(app.Definition.Counts.Select(c => c.Counted.Type), Is.EqualTo(new[] { Samples.Name("IScreen") }));
        });
    }
}
