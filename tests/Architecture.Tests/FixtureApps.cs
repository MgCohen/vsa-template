using Tests.Shared;

namespace EngineCore.Tests;

using System.Runtime.CompilerServices;
using Facts.Domain.Shared;
using Facts.Infrastructure;
using Model.Infrastructure;
using Model.Slices.CheckModel;
using Model.Slices.ExportModel;
using Operations.Domain.Shared;
using StateHelpers;
using Umpire.Architecture;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;
using Umpire.Config;
using Model = Umpire.CheckModel;
using Finding = Operations.Domain.Shared.Finding;
using FolderAlias = Umpire.Architecture.FolderAlias;
using Definition = Umpire.Architecture.Definition;

static class FixtureApps {
    public static readonly string Root = FixtureRoot();

    static readonly Lazy<CheckedApp> GoodMap = new(() => Load(new GoodDefinition(), AppContext.BaseDirectory, Block("GoodApp")));
    static readonly Lazy<CheckedApp> BadMap = new(() => Load(new BadDefinition(), AppContext.BaseDirectory, Block("BadApp")));

    public static CheckedApp Good => GoodMap.Value;

    public static CheckedApp Bad => BadMap.Value;

    public static string Block(string app) => Path.Combine(Root, app);

    public static CheckedApp Load(
        Definition definition, string bin, string blockFolder, ReadOptions? options = null, IReadOnlyList<FolderAlias>? aliases = null,
        IEnumerable<KeyValuePair<string, string>>? config = null) {
        var resolved = new ResolvedDefinition(definition);
        var externals = resolved.Parts.Where(p => p.IsExternal).Select(p => p.Assembly!).Distinct().ToList();
        using var reader = Engine.Tests.PdbSources.Reader(bin, options);
        var index = reader.Index();
        var app = index.AppDlls(blockFolder, []);
        var named = index.ExternalDlls(externals).Except(app).ToList();
        var source = new DllSource();
        var resolve = index.Dlls.Select(d => d.Path).ToList();
        var facts = source.Read(new DllQuery([.. app.Select(d => d.Path)], resolve, options?.SourceRoot));
        var state = new StateBlock(blockFolder) { Bridge = TypeChains.Of(resolved) };
        foreach (var projectFacts in DllProjectFacts.Of(facts, blockFolder)) {
            state.Save(projectFacts);
        }
        var libraries = source.Read(new DllQuery([.. named.Select(d => d.Path)], resolve, options?.SourceRoot))
            .Select(dll => LibraryExport.Of(DllProjectFacts.Of([dll], blockFolder)[0], DiskFiles.Mark(blockFolder, dll.Path))).ToList();
        DefinitionFile.Write(definition, state.Layout.Folder);
        var file = UmpireConfig.Find(blockFolder);
        var configured = FolderAliasConfig.Of(file, blockFolder);
        var checkConfig = Model.CheckConfig.Of(Model.CheckMode.Error) with {
            Severities = Model.StateModel.Severities(config ?? file.Values()),
            FolderAliases = [.. configured.Aliases.Concat(aliases ?? []).Select(a => new Model.FolderAlias(a.Folder, a.As))],
            IgnoredFolders = options?.IgnoredFolders ?? [],
        };
        var input = new Model.StateInput(blockFolder) {
            Mode = Model.CheckMode.Error,
            Projects = [.. app.Select(d => d.Name)],
            Libraries = libraries,
            Config = checkConfig,
            Selected = definition.GetType().FullName,
        };
        var setup = ExportModelHandler.Setup(options?.References ?? [], checkConfig, configured.BadKeys).ToList();
        return new CheckedApp(state, input, facts, setup);
    }

    public static string Line(Finding finding) {
        var file = Path.GetRelativePath(Root, finding.File!).Replace('\\', '/');
        return $"{file}({finding.Line}): error {finding.Code}: {finding.Message}";
    }

    static string FixtureRoot([CallerFilePath] string path = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", "Fixtures", "Architecture"));
}
