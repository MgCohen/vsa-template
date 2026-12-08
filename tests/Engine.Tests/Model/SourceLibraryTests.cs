using Tests.Shared;

namespace CheckModel.Tests;

using Umpire.CheckModel;

public sealed class SourceLibraryTests {
    const string EngineDefinition = "UmpireEngine.EngineDefinition";
    static readonly string configuration =
        Path.GetFileName(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
    static string EngineBin => BuiltEngine(Repo.Path("src", "engine", "artifacts", "bin", "Engine.Console", configuration));

    [Test]
    public void The_engine_check_finds_the_facts_of_each_concept_next_to_the_DLL() {
        var engine = Repo.Path("src", "engine");

        var app = StateModel.Load(StateFiles.Of(engine)!, new StateInput(engine) { Selected = EngineDefinition, Bin = EngineBin });

        Assert.That(app.Trust.NoFacts, Is.Empty);
    }

    [Test]
    public void The_compile_of_an_Umpire_project_writes_its_facts_next_to_its_DLL_with_paths_under_the_mapped_root() {
        var file = Path.Combine(EngineBin, "Umpire.Kernels.facts.json");

        var facts = FactsText.Read(File.ReadAllText(file));

        Assert.Multiple(() => {
            Assert.That(File.Exists(Path.Combine(EngineBin, "Umpire.Kernels.dll")), Is.True);
            Assert.That(facts.Files.Select(f => f.Path), Has.Some.EqualTo("/_/framework/Kernel/App/App.cs"));
            Assert.That(facts.ProjectFile, Is.Null);
        });
    }

    static string BuiltEngine(string folder) =>
        File.Exists(Path.Combine(folder, "umpire-engine.dll")) ? folder : throw new AssertionException(
            $"The test needs the build output of Engine.Console at {folder}. Build Umpire.slnx first.");
}
