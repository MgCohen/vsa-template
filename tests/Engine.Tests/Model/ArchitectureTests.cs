namespace CheckModel.Tests;

using Umpire.CheckModel;

[Parallelizable(ParallelScope.Self)]
public sealed class ArchitectureTests {
    [Test]
    public void A_type_gets_its_part_from_its_folder() {
        using var temp = new TempState();
        var app = temp.Load(Samples.Layers, Samples.File("Ui/Screen.cs", Samples.Type("Screen")));

        Assert.That(app.Model.Types.Select(t => app.Model.Map.Of(t.Ref)).OfType<Instance>().Single().Where, Is.EqualTo("Ui (Ui)"));
    }

    [Test]
    public void A_missing_facts_file_is_a_problem_and_does_not_stop_the_load() {
        using var temp = new TempState();
        temp.Save(Samples.Layers);

        var app = temp.Load(new StateInput(temp.Block) { Projects = ["Sample", "Missing"] });

        Assert.That(app.Trust.Problems.Single().Project, Is.EqualTo("Missing"));
    }

    [TestCase("{")]
    [TestCase("{\"format\":2}")]
    public void A_bad_facts_file_is_a_problem_and_does_not_stop_the_load(string text) {
        using var temp = new TempState();
        temp.Save(Samples.Layers);
        File.WriteAllText(temp.State.FactsFileOf("Sample"), text);

        Assert.That(temp.Load().Trust.Problems, Has.Count.EqualTo(1));
    }

    [Test]
    public void The_facts_file_of_the_caller_replaces_the_saved_one() {
        using var temp = new TempState();
        temp.Load(Samples.Layers, Samples.File("Ui/Old.cs", Samples.Type("Old")));
        var current = ProjectFacts.Of("Sample", [Samples.File("Ui/New.cs", Samples.Type("New"))]);

        var app = temp.Load(new StateInput(temp.Block) { Current = new CurrentProject(current, _ => []) });

        Assert.That(app.Model.Types.Where(t => t.Ref.Assembly == "Sample").Select(t => t.Ref.Name), Is.EqualTo(new[] { "New" }));
    }

    [Test]
    public void A_partial_type_is_one_type_with_the_facts_of_each_file() {
        using var temp = new TempState();
        var app = temp.Load(Samples.Layers,
            Samples.File("Ui/Screen.cs", Samples.Type("Screen", Samples.Use("First", 5))),
            Samples.File("Ui/Screen.Part.cs", Samples.Type("Screen", Samples.Use("Second", 6))));

        var instance = app.Model.Types.Select(t => app.Model.Map.Of(t.Ref)).OfType<Instance>().Single();
        var uses = app.Model.Types.Single(t => t.Ref.Name == "Screen").Relations.Where(r => r.Kind == Umpire.Architecture.RelationKind.Use);
        Assert.That(uses.Select(r => r.Target.Name), Is.EquivalentTo(new[] { "First", "Second" }));
        Assert.That(instance.Files.Select(Path.GetFileName), Is.EquivalentTo(new[] { "Screen.cs", "Screen.Part.cs" }));
    }
}
