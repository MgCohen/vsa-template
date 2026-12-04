namespace EngineCore.Tests;

using Facts.Domain.Shared;
using Facts.Infrastructure;
using Model.Infrastructure;
using PackVariant.Packs.Ecs.Definition;
using StateHelpers;
using Umpire.Architecture;
using Umpire.CheckModel.Export;
using Umpire.Vsa.Definition;
using Model = Umpire.CheckModel;

[Parallelizable(ParallelScope.Self)]
public sealed class LibraryChainTests {
    const string Project = "App";
    static readonly string[] DefinitionAssemblies = ["Umpire.Architecture", "Umpire.Kernels.Definition", "Umpire.Vsa", "Ecs.Definition"];
    static readonly Lazy<IReadOnlyList<Model.Snapshot>> libraries = new(Libraries);

    [Test]
    public void A_module_count_of_a_feature_is_checked_with_the_library_facts_in_State() {
        using var state = Block(new VsaArchitecture(), "App/Features/Notes/Domain/Note.cs");
        foreach (var library in libraries.Value) {
            state.Save(library with { Block = "libraries/" + library.Project });
        }

        Assert.That(ModuleCounts(state, new VsaArchitecture(), []), Has.Some.Contains("Notes"));
    }

    [Test]
    public void A_module_count_of_a_feature_is_checked_with_the_library_facts_of_the_package() {
        using var state = Block(new VsaArchitecture(), "App/Features/Notes/Domain/Note.cs");
        var shipped = libraries.Value.Select(library => Model.SnapshotText.Read(library.Write())).ToList();

        Assert.That(ModuleCounts(state, new VsaArchitecture(), shipped), Has.Some.Contains("Notes"));
    }

    [Test]
    public void A_module_count_of_a_pack_variant_is_checked_with_the_library_facts() {
        using var state = Block(new EcsArchitecture(), "App/EcsFeatures/Combat/Components/Health.cs");
        var shipped = libraries.Value.Select(library => Model.SnapshotText.Read(library.Write())).ToList();

        Assert.That(ModuleCounts(state, new EcsArchitecture(), shipped), Has.Some.Contains("Combat"));
    }

    [Test]
    public void A_module_count_of_a_feature_is_not_checked_with_no_facts_of_its_concept() {
        using var state = Block(new VsaArchitecture(), "App/Features/Notes/Domain/Note.cs");

        Assert.That(ModuleCounts(state, new VsaArchitecture(), []), Is.Empty);
    }

    static StateBlock Block(Architecture definition, string path) {
        var state = new StateBlock();
        ArchitectureFile.Write(definition, state.Layout.Folder);
        var name = new Model.TypeName("App." + Path.GetFileNameWithoutExtension(path), Project);
        var content = new Model.TypeContent(
            Model.TypeKind.Class, Model.MemberAccess.Public, false, false, true, false, false, false, false, [], [], [], [name], [], [], [], []);
        var type = new Model.TypeFacts(name, new Model.TypeLocation("App", 1, 1), content, []);
        state.Save(Model.Snapshot.Of(Project, [new Model.FileFacts(path, false, [type])]));
        return state;
    }

    static IReadOnlyList<string> ModuleCounts(StateBlock state, Architecture definition, IReadOnlyList<Model.Snapshot> shipped) {
        var input = new Model.StateInput(state.Block) { Mode = Model.CheckMode.Error, Projects = [Project], Libraries = shipped };
        var app = state.Load(definition.GetType().FullName!, input);
        var report = new Model.Report();
        Model.CountCheck.Run(app, app.Types, report);
        return [.. report.Findings.Where(f => f.Code == Model.RuleCodes.Count && f.Text.Contains("Module", StringComparison.Ordinal))
            .Select(f => f.Text)];
    }

    static List<Model.Snapshot> Libraries() {
        var bin = AppContext.BaseDirectory;
        var resolve = Directory.GetFiles(bin, "*.dll").ToList();
        var dlls = DefinitionAssemblies.Select(name => Path.Combine(bin, name + ".dll")).ToList();
        var facts = new DllSource().Read(new DllQuery(dlls, resolve, null));
        return [.. facts.Select(dll => LibraryExport.Of(DllSnapshots.Of([dll], bin)[0], null))];
    }
}
