namespace Umpire.CheckModel;

using System.Text.RegularExpressions;
using Facts.Infrastructure;
using Umpire.Config;
using Umpire.Utility;

// The input of one check of a block from State/. Projects, InnerBlocks, Definition and Libraries are optional: the build
// job gives them from its earlier operations, and a check with no compile (--model true) finds them in State/.
public sealed record StateInput(string Block) {
    public CheckMode? Mode { get; init; }
    public IReadOnlyList<string>? Projects { get; init; }
    public IReadOnlyList<string>? InnerBlocks { get; init; }
    public IReadOnlyList<string>? IgnoredFolders { get; init; }
    public string? Definition { get; init; }
    public IReadOnlyList<Snapshot> Libraries { get; init; } = [];
    public string? Target { get; init; }
    public CurrentProject? Current { get; init; }
    public string? Selected { get; init; }
    public CheckConfig? Config { get; init; }

    // The compile check: no DLL facts, so a type with no source path is not placed, and a use of an unknown type is not checked.
    public bool IgnoresUnknown { get; init; }
}

// The check model of one block, made at each run from State/ and .umpireconfig. No block file and no definition file.
public static class StateModel {
    const string IgnoredFoldersKey = "umpire.check.ignored_folders";
    const string LibraryFolder = "libraries";
    const string ExternalRoot = "/_/externals/";
    static readonly char[] ListSeparators = [',', ';'];
    static readonly Regex SeverityKey =
        new(@"^umpire\.(?<code>UMP\d+)\.severity$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // The architecture of a block: selection (a), the kernel of the app entry in the facts of its projects (selection (b)),
    // umpire.architecture of the block config, and the architecture that the job loaded (the first build, before the analyzer
    // can read the architecture file).
    public static string? DefinitionNameOf(StateFiles state, string block, IReadOnlyList<SavedSnapshot> own, string? loaded) =>
        state.ByDefinitionFolder(block)
        ?? state.ByKernel(AppKernels.Of(own.Select(s => s.Snapshot)))
        ?? Configured(block)
        ?? loaded;

    // The snapshots of the block, with no snapshot of its definition project.
    public static IReadOnlyList<SavedSnapshot> OwnOf(StateFiles state, string block, IReadOnlyList<string>? projects = null) {
        var definition = state.DefinitionOf(block);
        var own = state.SnapshotsOf(block).Where(s => !ReferenceEquals(s, definition));
        return projects is null ? [.. own] : [.. own.Where(s => projects.Contains(s.Snapshot.Project, StringComparer.OrdinalIgnoreCase))];
    }

    public static Architecture Load(StateFiles state, StateInput input) {
        var block = BlockPath.Full(input.Block);
        var own = OwnOf(state, block, input.Projects);
        var name = (input.Selected is { } selected && state.Definition(selected) is not null ? selected : null)
            ?? DefinitionNameOf(state, block, own, input.Definition)
            ?? throw new InvalidOperationException(
                $"no architecture of the block {block} is in {state.Layout.Architectures}. Build the block, or set {RootConfig.ArchitectureKey}");
        var architecture = state.Definition(name)
            ?? throw new InvalidOperationException($"{state.Layout.ArchitectureFile(name)} does not exist. Build the block again");
        var problems = new List<SnapshotProblem>(state.Problems);
        var current = input.Current?.Snapshot;
        var loadedOwn = new List<LoadedSnapshot>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (current is not null) {
            names.Add(current.Project);
            loadedOwn.Add(LoadedSnapshot.Of(block, current));
        }
        foreach (var project in own.GroupBy(s => s.Snapshot.Project, StringComparer.OrdinalIgnoreCase).Where(g => names.Add(g.Key))) {
            loadedOwn.Add(OfTarget(project, input.Target).Loaded);
        }
        foreach (var missing in (input.Projects ?? []).Where(names.Add)) {
            problems.Add(new SnapshotProblem(missing, state.Layout.SnapshotFile(missing, null, null), "the snapshot does not exist"));
        }
        var others = Others(state, block, loadedOwn, names, input.Target);
        var libraries = input.Libraries.Where(l => names.Add(l.Project)).Select(l => LoadedSnapshot.Of(block, l)).ToList();
        libraries.AddRange(Libraries(state, block, [.. loadedOwn, .. others], names));
        var facts = new List<LoadedSnapshot>([.. loadedOwn, .. others, .. libraries]);
        var rest = RestOf(state, names, input.Target);
        facts.AddRange(rest);
        var loadedProjects = new HashSet<string>(loadedOwn.Concat(others).Select(s => s.Snapshot.Project), StringComparer.OrdinalIgnoreCase);
        var shadowed = RestOf(state, loadedProjects, input.Target).Where(s => names.Contains(s.Snapshot.Project));
        var merged = TypeMerge.Of([.. loadedOwn, .. others, .. shadowed, .. libraries, .. rest], architecture.Data, loaded => SourceOf(loaded, state));
        var resolution = DataResolve.Of(architecture.Data, new MergedChains(merged.Types, Library, state.Bridge));
        problems.AddRange(resolution.NoFacts.Select(concept => new SnapshotProblem(
            concept.Assembly, architecture.File, $"no facts of concept {concept.FullName}, so the concept matches only itself.", IsLibrary: true)));
        var inputs = new Inputs(
            new Sources(DefinitionSources(state, block, architecture)), Config(input, block, state), architecture.Data, facts);
        var set = new SnapshotSet(current, loadedOwn, others, libraries, problems) {
            Pathless = [.. libraries.Where(l => l.Snapshot.Files.All(f => f.Path.StartsWith(ExternalRoot, StringComparison.Ordinal)))
                .Select(l => l.Snapshot.Project)],
            IgnoresUnknown = input.IgnoresUnknown,
        };
        return new Architecture(inputs, merged, resolution, block, set, input.Current, DiskState.Instance);
    }

    public static CheckConfig Config(StateInput input, string block, StateFiles state) {
        if (input.Config is { } given) {
            return given with {
                Mode = input.Mode ?? given.Mode,
                InnerBlocks = input.InnerBlocks is { } blocks ? [.. blocks.Select(folder => Relative(block, folder))] : given.InnerBlocks,
                IgnoredFolders = input.IgnoredFolders ?? given.IgnoredFolders,
            };
        }
        var config = UmpireConfig.Find(block);
        var inner = input.InnerBlocks ?? InnerOf(state, block);
        return new CheckConfig(
            input.Mode ?? CheckModes.Of(config.Value(CheckModes.Key)),
            Severities(config.Values()),
            [.. FolderAliasConfig.Of(config, block).Aliases.Select(alias => new FolderAlias(alias.Folder, alias.As))],
            input.IgnoredFolders ?? List(config.Value(IgnoredFoldersKey)),
            [.. inner.Select(folder => Relative(block, folder))],
            [.. Inputs(config, block)]);
    }

    public static Dictionary<string, string> Severities(IEnumerable<KeyValuePair<string, string>> config) {
        var severities = new Dictionary<string, string>();
        foreach (var pair in config) {
            if (SeverityKey.Match(pair.Key) is { Success: true } key) {
                severities[key.Groups["code"].Value.ToUpperInvariant()] = pair.Value;
            }
        }
        return severities;
    }

    static string? Configured(string block) {
        try {
            return RootConfig.DefinitionNameOf(UmpireConfig.Find(block));
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
            return null;
        }
    }

    static List<LoadedSnapshot> RestOf(StateFiles state, HashSet<string> loaded, string? target) => [.. state.Snapshots
        .Where(s => !loaded.Contains(s.Snapshot.Project)).GroupBy(s => s.Snapshot.Project, StringComparer.OrdinalIgnoreCase)
        .Select(project => OfTarget(project, target).Loaded)];

    static string SourceOf(LoadedSnapshot loaded, StateFiles state) =>
        state.Snapshots.FirstOrDefault(s => ReferenceEquals(s.Snapshot, loaded.Snapshot)) is { } saved ? $"{loaded.Snapshot.Project} ({saved.File})"
        : loaded.Snapshot.Source is { Path.Length: > 0 } mark ? $"{loaded.Snapshot.Project} ({mark.Path})"
        : loaded.Snapshot.Project;

    static SavedSnapshot OfTarget(IEnumerable<SavedSnapshot> project, string? target) {
        var all = project.ToList();
        return all.FirstOrDefault(s => target is not null && string.Equals(s.Snapshot.Target, target, StringComparison.OrdinalIgnoreCase))
            ?? all[0];
    }

    // The inner blocks with no value from the job: the blocks of other snapshots under this block.
    static IReadOnlyList<string> InnerOf(StateFiles state, string block) => [.. state.Snapshots.Select(state.BlockOf)
        .Where(folder => !string.Equals(BlockPath.Full(folder), block, RelativePath.Comparison) && BlockPath.IsUnder(block, folder))
        .Distinct(StringComparer.OrdinalIgnoreCase)];

    // The snapshots of other blocks that the own projects reference, also through other references.
    static List<LoadedSnapshot> Others(
        StateFiles state, string block, IReadOnlyList<LoadedSnapshot> own, HashSet<string> names, string? target) {
        var byProject = state.Snapshots.Where(s => !string.Equals(state.BlockOf(s), block, RelativePath.Comparison))
            .GroupBy(s => s.Snapshot.Project, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => OfTarget(g, target), StringComparer.OrdinalIgnoreCase);
        var others = new List<LoadedSnapshot>();
        var next = new Queue<LoadedSnapshot>(own);
        while (next.Count > 0) {
            foreach (var reference in next.Dequeue().Snapshot.References) {
                if (byProject.TryGetValue(reference.Name, out var other) && names.Add(reference.Name)) {
                    others.Add(other.Loaded);
                    next.Enqueue(other.Loaded);
                }
            }
        }
        return others;
    }

    // The facts of the other external assemblies: the library file that the engine ships, else the externals of the snapshots.
    static List<LoadedSnapshot> Libraries(StateFiles state, string block, IReadOnlyList<LoadedSnapshot> loaded, HashSet<string> names) {
        var libraries = new List<LoadedSnapshot>();
        var externals = loaded.SelectMany(s => s.Snapshot.Externals ?? []).GroupBy(t => t.Name.Assembly, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.GroupBy(t => t.Name).Select(t => t.First()).ToList(), StringComparer.OrdinalIgnoreCase);
        var assemblies = loaded.SelectMany(s => s.Snapshot.References.Select(r => r.Name)).Concat(externals.Keys)
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.Ordinal).ToList();
        foreach (var assembly in assemblies.Where(names.Add)) {
            if (Shipped(assembly) is { } shipped) {
                try {
                    libraries.Add(LoadedSnapshot.Of(block,
                        SnapshotText.Read(StateFile.Read(shipped)) with { Source = DiskFiles.Mark(block, shipped) }));
                    continue;
                } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
                    names.Remove(assembly);
                }
            }
            if (externals.TryGetValue(assembly, out var types)) {
                var file = new FileFacts(ExternalRoot + assembly + ".cs", false, types);
                libraries.Add(LoadedSnapshot.Of(block, Snapshot.Of(assembly, [file]) with { Source = DiskFiles.Mark(block, state.Folder) }));
            }
        }
        return libraries;
    }

    public static Snapshot? Library(string assembly) {
        try {
            return Shipped(assembly) is { } file ? SnapshotCache.Read(file) : null;
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
            return null;
        }
    }

    static IReadOnlyList<FileMark> DefinitionSources(StateFiles state, string block, SavedArchitecture architecture) {
        if (state.DefinitionOf(block) is not { } definition) {
            return [DiskFiles.Mark(block, architecture.File)];
        }
        var written = File.GetLastWriteTimeUtc(definition.File);
        var sources = definition.Snapshot.Files.Where(f => !f.IsGenerated).Select(definition.Loaded.FileOf)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(file => File.GetLastWriteTimeUtc(file) > written ? Old(block, file) : DiskFiles.Mark(block, file))
            .OrderBy(mark => mark.Path, StringComparer.Ordinal);
        return written > File.GetLastWriteTimeUtc(architecture.File) ? [.. sources, Old(block, architecture.File)] : [.. sources];
    }

    static FileMark Old(string block, string file) => DiskFiles.Mark(block, file) with { Hash = FileMark.Unknown, Modified = 0 };

    static string? Shipped(string assembly) {
        var file = LibrariesFolder() is { } folder ? Path.Combine(folder, assembly + ".json") : null;
        return file is not null && File.Exists(file) ? file : null;
    }

    public static IReadOnlyList<string> ShippedLibraries() => LibrariesFolder() is { } folder && Directory.Exists(folder)
        ? [.. Directory.GetFiles(folder, "*.json").OrderBy(file => file, StringComparer.Ordinal)]
        : [];

    static string? LibrariesFolder() {
        var folder = Path.GetDirectoryName(typeof(StateModel).Assembly.Location);
        return folder is null || folder.Length == 0 ? null : Path.Combine(folder, LibraryFolder);
    }

    static IEnumerable<FileMark> Inputs(UmpireConfig config, string block) =>
        (config.FilePath is { } file ? new[] { file } : [])
            .Concat(SourceFiles.ProjectFiles(block)).Concat(SourceFiles.ConfigFiles(block))
            .Distinct(StringComparer.OrdinalIgnoreCase).Select(file => DiskFiles.Mark(block, file));

    static string[] List(string? list) =>
        list is null ? [] : [.. list.Split(ListSeparators).Select(item => item.Trim()).Where(item => item.Length > 0)];

    static string Relative(string folder, string path) => RelativePath.Of(folder, path).Replace('\\', '/');
}
