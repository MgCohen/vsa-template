namespace Model.Slices.ExportModel;

using Facts.Domain.Shared;
using Facts.Domain.Shared.Dll;
using Facts.Infrastructure;
using Model.Infrastructure;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Umpire.Architecture;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;
using Umpire.Config;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;
using Data = Umpire.CheckModel;
using Finding = Operations.Domain.Shared.Finding;

// The one writer of State/Architectures/: the definition that LoadApp loaded, with the source files of the definition. The
// sources are the files of the snapshot of the definition project (the snapshot with its files in <block>/Definition/), else
// the source files of the definition types in the PDB of the bin DLLs.
sealed class ExportModelHandler(RunOptions options, IFactSource<DllQuery, IReadOnlyList<DllFacts>> dlls)
    : CommandHandler<ExportModelCommand, ExportModelResult> {
    public override Task<Result<ExportModelResult>> HandleAsync(IEnvelope<ExportModelCommand> envelope) =>
        Task.FromResult<Result<ExportModelResult>>(Export(envelope.Message));

    ExportModelResult Export(ExportModelCommand command) {
        var app = command.App;
        var block = app.Blocks.Current.Folder;
        var config = UmpireConfig.Find(block);
        var aliases = FolderAliasConfig.Of(config, block);
        var settings = BlockSettings.Of(block) with {
            Mode = command.Mode == ReportMode.Error ? Data.CheckMode.Error : Data.CheckMode.Warn,
            Severities = StateModel.Severities(config.Values()),
        };
        var state = StateFiles.Of(block, command.State);
        if (state is not null) {
            ArchitectureFile.Write(app.Architecture, SourcesOf(state, block, command), state.Folder);
        }
        var problems = new List<Finding>();
        var libraries = ExternalDlls(command, new ResolvedArchitecture(app.Architecture), problems);
        return new ExportModelResult(
            [.. Setup(options.References, settings, aliases.BadKeys), .. problems], state?.Folder ?? "", app.Architecture.GetType().FullName!) {
            Libraries = libraries,
        };
    }

    // The facts of the DLLs that an External of the definition names, with the source paths of their PDB (S4-7): the
    // externals of the snapshots have no source path, so a kernel body of an Umpire DLL does not bind without them.
    List<Data.Snapshot> ExternalDlls(ExportModelCommand command, ResolvedArchitecture resolved, List<Finding> problems) {
        var block = command.App.Blocks.Current.Folder;
        var projects = new HashSet<string>(command.App.Projects, StringComparer.OrdinalIgnoreCase);
        var externals = resolved.Parts.Where(p => p.IsExternal).Select(p => p.Assembly!).Distinct().ToList();
        var bin = command.Bin.Dlls.ToDictionary(dll => dll.Path, StringComparer.OrdinalIgnoreCase);
        var named = command.App.Dlls.Where(bin.ContainsKey).Where(dll => !projects.Contains(bin[dll].Name)
            && externals.Any(e => bin[dll].Name == e || bin[dll].Name.StartsWith(e + ".", StringComparison.Ordinal))).ToList();
        if (named.Count == 0) {
            return [];
        }
        var read = dlls.Read(new DllQuery(named, [.. command.Bin.Dlls.Select(d => d.Path)], options.SourceRoot))
            .ToDictionary(facts => facts.Path, StringComparer.OrdinalIgnoreCase);
        foreach (var dll in named.Where(dll => !read.ContainsKey(dll))) {
            problems.Add(new Finding(DataCodes.NoSnapshot, FindingSeverity.Warning,
                $"The check has no facts of the types of {bin[dll].Name}: the DLL {dll} or its PDB cannot be read. A use of these types is "
                + "not checked. Build the project again, for example with dotnet build --no-incremental."));
        }
        return [.. named.Where(read.ContainsKey)
            .Select(dll => LibraryExport.Of(DllSnapshots.Of([read[dll]], block)[0], DiskFiles.Mark(block, dll)))];
    }

    static IReadOnlyList<string> SourcesOf(StateFiles state, string block, ExportModelCommand command) {
        if (state.DefinitionOf(block) is { } definition) {
            return [.. definition.Snapshot.Files.Where(file => !file.IsGenerated).Select(definition.Loaded.FileOf)];
        }
        var sources = BinIndex.Sources(command.Bin.Dlls).ToDictionary(s => s.Key, s => s.Value.File);
        var files = DefinitionSources.FilesOf(new ResolvedArchitecture(command.App.Architecture), sources);
        return files.Count > 0 ? files : PackageDll(command.App.Architecture);
    }

    // A definition from a package has no source file on disk: its mark is the definition DLL that the job loaded.
    static IReadOnlyList<string> PackageDll(Umpire.Architecture.Architecture architecture) =>
        architecture.GetType().Assembly.Location is { Length: > 0 } dll && File.Exists(dll) ? [dll] : [];

    internal static IEnumerable<Finding> Setup(IReadOnlyList<string> references, BlockSettings settings, IReadOnlyList<string> badAliases) {
        var found = references.Where(folder => !Directory.Exists(folder)).Select(folder => new Finding(
            RuleCodes.MissingReference, FindingSeverity.Warning,
            $"The reference folder {folder} does not exist, so the checks do not read its DLLs. "
            + "Make the folder, or remove it from umpire.check.references (--references)."))
            .Concat(badAliases.Select(key => new Finding(RuleCodes.BadFolderAlias, FindingSeverity.Warning,
                $"The folder alias {key} in {FolderAliasConfig.Key} is not a list of folders, so the checks do not use it. "
                + $"Write it as \"{key}\" = [\"\", \"App\"], with quotes on the key.")));
        foreach (var finding in found) {
            if (settings.SeverityOf(finding.Code, Data.Severity.Warning) is { } severity) {
                yield return finding with { Severity = SeverityOf(severity) };
            }
        }
    }

    static FindingSeverity SeverityOf(Data.Severity severity) => severity switch {
        Data.Severity.Error => FindingSeverity.Error,
        Data.Severity.Warning => FindingSeverity.Warning,
        _ => FindingSeverity.Info,
    };
}
