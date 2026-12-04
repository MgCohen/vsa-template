using Tests.Shared;

namespace CheckModel.Tests;

using Umpire.CheckModel;

public sealed class SourceLibraryTests {
    const string EngineDefinition = "UmpireEngine.EngineDefinition";
    static readonly string configuration =
        Path.GetFileName(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
    static readonly string EngineBin = Repo.Path("src", "engine", "artifacts", "bin", "Engine.Console", configuration);

    [TestCase("Umpire.Utility.BuildOutput", "Umpire.Kernels", "KernelParts.Paths", "framework/Kernel/Paths/BuildOutput.cs")]
    [TestCase("Umpire.Messages.Contracts.IBus", "Umpire.Messages.Contracts", "MessagesParts.Contracts", "framework/Components/Messages/Contracts/IBus.cs")]
    [TestCase("Umpire.Messages.Contracts.Result`1", "Umpire.Messages.Contracts", "MessagesParts.Contracts", "framework/Components/Messages/Contracts/Result.cs")]
    [TestCase("Umpire.Vsa.Handlers.Commands.CommandHandler`2", "Umpire.Vsa.Handlers.Commands", "Handlers.Commands",
        "packs/Vsa/Kernel/Handlers/Commands/CommandHandler.cs")]
    public void The_engine_check_binds_an_Umpire_type_to_its_kernel_part_from_the_facts_next_to_the_DLL(
        string type, string assembly, string part, string path) {
        var engine = Repo.Path("src", "engine");

        var app = StateModel.Load(StateFiles.Of(engine)!, new StateInput(engine) { Selected = EngineDefinition, Bin = EngineBin });
        var target = app.TargetOf(new TypeName(type, assembly));

        Assert.Multiple(() => {
            Assert.That(target?.Placement.Part.Name, Is.EqualTo(part));
            Assert.That(target?.Type?.File.Replace(Path.DirectorySeparatorChar, '/'), Does.EndWith("/_/" + path));
            Assert.That(app.NoFacts, Is.Empty);
        });
    }

    [Test]
    public void The_compile_of_an_Umpire_project_writes_its_facts_next_to_its_DLL_with_paths_under_the_mapped_root() {
        var file = Path.Combine(EngineBin, "Umpire.Kernels.facts.json");

        var facts = FactsText.Read(File.ReadAllText(file), "Umpire.Kernels");

        Assert.Multiple(() => {
            Assert.That(File.Exists(Path.Combine(EngineBin, "Umpire.Kernels.dll")), Is.True);
            Assert.That(facts.Files.Select(f => f.Path), Has.Some.EqualTo("/_/framework/Kernel/Paths/BuildOutput.cs"));
            Assert.That(facts.ProjectFile, Is.Null);
        });
    }
}
