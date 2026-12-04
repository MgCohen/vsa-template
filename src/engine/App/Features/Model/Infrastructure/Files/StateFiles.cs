namespace Umpire.CheckModel;

using Umpire.Config;
using Umpire.Utility;

// The State/ folder of one root config. The check reads only these files: State/Architectures/ and State/Snapshots/.
// The paths in the snapshots (block, projectFile) and in the architecture files (sources) are relative to Root.
public sealed class StateFiles {
    const string DefinitionFolder = "Definition";

    readonly Lazy<IReadOnlyList<SavedSnapshot>> snapshots;
    readonly Lazy<IReadOnlyList<SavedArchitecture>> architectures;
    readonly List<SnapshotProblem> problems = [];
    readonly Lazy<IConceptChains> chains;

    StateFiles(string folder, string root, IConceptChains? given) {
        Layout = new StateLayout(folder);
        Root = BlockPath.Full(root);
        snapshots = new(() => ReadSnapshots());
        architectures = new(() => ReadArchitectures());
        chains = new(() => new FactsConceptChains(() => Snapshots.Select(s => s.Snapshot), StateModel.Library, given));
    }

    public StateLayout Layout { get; }

    public string Folder => Layout.Folder;

    public string Root { get; }

    // The snapshots whose project file exists. A snapshot with no projectFile (a test, an old file) is kept.
    public IReadOnlyList<SavedSnapshot> Snapshots => snapshots.Value;

    public IReadOnlyList<SavedArchitecture> Architectures => architectures.Value;

    public IReadOnlyList<SnapshotProblem> Problems {
        get {
            _ = snapshots.Value;
            return problems;
        }
    }

    // The State/ folder of a block: given (--state) wins, else umpire.paths.state of the root config. Null with neither.
    public static StateFiles? Of(string block, string? given = null, IConceptChains? chains = null) {
        var root = RootConfig.Find(block);
        var folder = given is { Length: > 0 } ? Path.GetFullPath(given) : root?.StateFolder;
        return folder is null ? null : new StateFiles(folder, RootOf(root, folder), chains);
    }

    public static StateFiles At(string folder, string root, IConceptChains? chains = null) => new(folder, root, chains);

    public string FullPath(string relative) => BlockPath.In(Root, relative);

    public string BlockOf(SavedSnapshot saved) => saved.Snapshot.Block is { Length: > 0 } block ? FullPath(block) : Root;

    public IReadOnlyList<SavedSnapshot> SnapshotsOf(string block) =>
        [.. Snapshots.Where(s => IsSame(BlockOf(s), block))];

    // The snapshot of the definition project of a block: all its files are in <block>/Definition/.
    public SavedSnapshot? DefinitionOf(string block) {
        var folder = Path.Combine(BlockPath.Full(block), DefinitionFolder);
        return Snapshots.FirstOrDefault(s => s.Snapshot.Files.Count > 0
            && s.Snapshot.Files.All(file => BlockPath.IsUnder(folder, s.Loaded.FileOf(file))));
    }

    // Selection (a): the block has a Definition/ folder, and the facts of its definition project have the architecture type,
    // else one of the types of the architecture.
    public string? ByDefinitionFolder(string block) {
        var folder = Path.Combine(BlockPath.Full(block), DefinitionFolder);
        if (!Directory.Exists(folder) || DefinitionOf(block) is not { } definition) {
            return null;
        }
        var local = new HashSet<string>(definition.Snapshot.Files.SelectMany(f => f.Types).Select(t => t.Name.FullName), StringComparer.Ordinal);
        var named = Architectures.Where(a => local.Contains(a.Data.NameType.FullName)).ToList();
        return Only(named.Count > 0 ? named : [.. Architectures.Where(a => a.Data.Types.Any(t => local.Contains(t.Name)))]);
    }

    // Selection (b): the first kernel of the chain (most derived first) that the kernel field of one architecture file names.
    public string? ByKernel(IEnumerable<string> kernels) {
        foreach (var kernel in kernels) {
            var found = Architectures.Where(a => a.Data.KernelName == kernel).ToList();
            if (found.Count > 0) {
                return Only(found);
            }
        }
        return null;
    }

    public SavedArchitecture? Architecture(string fullTypeName) =>
        Architectures.FirstOrDefault(a => a.Name == fullTypeName);

    // The clean step: deletes each snapshot file whose project file does not exist. It returns the deleted files.
    public IReadOnlyList<string> Clean() {
        var removed = new List<string>();
        foreach (var file in Files(Layout.Snapshots, StateLayout.SnapshotExtension)) {
            try {
                if (SnapshotCache.Read(file).ProjectFile is { Length: > 0 } project && !File.Exists(FullPath(project))) {
                    File.Delete(file);
                    removed.Add(file);
                }
            } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
                continue;
            }
        }
        return removed;
    }

    static string? Only(List<SavedArchitecture> found) => found.Count == 1 ? found[0].Name : null;

    static bool IsSame(string one, string other) =>
        string.Equals(BlockPath.Full(one), BlockPath.Full(other), RelativePath.Comparison);

    // The paths are relative to the folder of the root config (decision 11), also with --state. With no config, the folder
    // above State/.
    static string RootOf(RootConfig? root, string folder) => root?.Folder ?? Path.GetDirectoryName(folder) ?? folder;

    List<SavedSnapshot> ReadSnapshots() {
        var found = new List<SavedSnapshot>();
        foreach (var file in Files(Layout.Snapshots, StateLayout.SnapshotExtension)) {
            try {
                var snapshot = SnapshotCache.Read(file);
                if (snapshot.ProjectFile is { Length: > 0 } project && !File.Exists(FullPath(project))) {
                    continue;
                }
                var block = snapshot.Block is { Length: > 0 } relative ? FullPath(relative) : Root;
                found.Add(new SavedSnapshot(file, snapshot, LoadedSnapshot.Of(block, snapshot)));
            } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
                problems.Add(new SnapshotProblem(Path.GetFileName(file), file, e.Message));
            }
        }
        return found;
    }

    List<SavedArchitecture> ReadArchitectures() {
        var found = new List<SavedArchitecture>();
        foreach (var file in Files(Layout.Architectures, StateLayout.ArchitectureExtension)) {
            try {
                var name = Path.GetFileName(file).Substring(0, Path.GetFileName(file).Length - StateLayout.ArchitectureExtension.Length);
                var text = StateFile.Read(file);
                if (!DefinitionData.IsCurrent(text)) {
                    continue;
                }
                var data = DefinitionData.Read(text);
                found.Add(new SavedArchitecture(name, file, data, () => DataResolve.Of(data, chains.Value)));
            } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
                continue;
            } catch (FormatException e) {
                throw new FormatException($"{file} cannot be read: {e.Message}", e);
            }
        }
        return found;
    }

    static IEnumerable<string> Files(string folder, string extension) => Directory.Exists(folder)
        ? Directory.GetFiles(folder, "*" + extension).OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
        : [];
}

public sealed record SavedSnapshot(string File, Snapshot Snapshot, LoadedSnapshot Loaded);

public sealed class SavedArchitecture {
    readonly Lazy<DataResolution> resolution;

    public SavedArchitecture(string name, string file, DefinitionData data, Func<DataResolution> resolve) {
        Name = name;
        File = file;
        Data = data;
        resolution = new(resolve);
    }

    public string Name { get; }
    public string File { get; }
    public DefinitionData Data { get; }
    public Definition Definition => resolution.Value.Definition;
    public IReadOnlyList<TypeName> NoFacts => resolution.Value.NoFacts;

    public IReadOnlyList<SnapshotProblem> Problems => [.. resolution.Value.NoFacts.Select(concept => new SnapshotProblem(
        concept.Assembly, File, $"no facts of concept {concept.FullName}, so the concept matches only itself.", IsLibrary: true))];
}
