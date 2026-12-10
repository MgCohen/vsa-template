namespace Umpire.CheckModel;

using Facts.Infrastructure.Json;
using Umpire.Config;
using Umpire.IO;

// The State/ folder of one root config. The check reads only these files: State/Definitions/ and State/Facts/.
// The paths in the facts files and in the definition files (sources) are relative to Root.
public sealed class StateFiles {
    const string DefinitionFolder = "Definition";

    readonly Lazy<IReadOnlyList<SavedFacts>> facts;
    readonly Lazy<IReadOnlyList<SavedDefinition>> definitions;
    readonly List<FactsProblem> problems = [];
    readonly List<SkippedDefinition> skipped = [];
    IgnoredFolders? ignored;

    StateFiles(string folder, string root, IConceptChains? bridge) {
        Layout = StateLayout.For(folder, root);
        Root = BlockPath.Full(root);
        Bridge = bridge;
        facts = new(() => ReadFacts());
        definitions = new(() => ReadDefinitions());
    }

    public string Folder => Layout.Folder;

    public string Root { get; }

    public IConceptChains? Bridge { get; }

    // The facts files whose project file exists. A facts file with no projectFile (a test, an old file) is kept.
    public IReadOnlyList<SavedFacts> Facts => facts.Value;

    public IReadOnlyList<SavedDefinition> Definitions => definitions.Value;

    public IReadOnlyList<SkippedDefinition> SkippedDefinitions {
        get {
            _ = definitions.Value;
            return skipped;
        }
    }

    public IReadOnlyList<FactsProblem> Problems {
        get {
            _ = facts.Value;
            return problems;
        }
    }

    internal StateLayout Layout { get; }

    IgnoredFolders Ignored => ignored ??= RootConfig.IgnoredIn(Root);

    // The State/ folder of a block: given (--state) wins, else umpire.paths.state of the root config. Null with neither.
    public static StateFiles? Of(string block, string? given = null, IConceptChains? chains = null) {
        var root = RootConfig.Find(block);
        var folder = given is { Length: > 0 } ? Path.GetFullPath(given) : root?.StateFolder;
        return folder is null ? null : new StateFiles(folder, RootOf(RootConfig.OwnerOf(folder) ?? root, folder), chains);
    }

    public static StateFiles At(string folder, string root, IConceptChains? chains = null) => new(folder, root, chains);

    public string FullPath(string relative) => BlockPath.In(Root, relative);

    public string BlockOf(SavedFacts saved) => saved.ProjectFacts.Block is { Length: > 0 } block ? FullPath(block) : Root;

    public IReadOnlyList<SavedFacts> FactsOf(string block) =>
        [.. Facts.Where(s => IsSame(BlockOf(s), block))];

    // The facts file of the definition project of a block: all its files are in <block>/Definition/.
    public SavedFacts? DefinitionOf(string block) {
        var folder = Path.Combine(BlockPath.Full(block), DefinitionFolder);
        return Facts.FirstOrDefault(s => s.ProjectFacts.Files.Count > 0
            && s.ProjectFacts.Files.All(file => BlockPath.IsUnder(folder, s.Loaded.FileOf(file))));
    }

    public string? ByDefinitionFolder(string block) {
        var folder = Path.Combine(BlockPath.Full(block), DefinitionFolder);
        if (!Directory.Exists(folder) || DefinitionOf(block) is not { } definition) {
            return null;
        }
        var local = new HashSet<string>(definition.ProjectFacts.Local.Where(t => t.Paths.Count > 0).Select(t => t.Ref.FullName), StringComparer.Ordinal);
        var named = Definitions.Where(a => local.Contains(a.Data.NameType.FullName)).ToList();
        return Only(named.Count > 0 ? named : [.. Definitions.Where(a => a.Data.Types.Any(t => local.Contains(t.Name)))]);
    }

    // Selection (b): the first kernel of the chain (most derived first) that the kernel field of one definition file names.
    public string? ByKernel(IEnumerable<string> kernels) {
        foreach (var kernel in kernels) {
            var found = Definitions.Where(a => a.Data.KernelName == kernel).ToList();
            if (found.Count > 0) {
                return Only(found);
            }
        }
        return null;
    }

    public SavedDefinition? Definition(string fullTypeName) =>
        Definitions.FirstOrDefault(a => a.Name == fullTypeName);

    // The clean step: deletes each facts file whose project file does not exist (with no project file, whose project folder does not
    // exist). It also deletes a facts file that a newer facts file of another project covers (an assembly that got a new name): one
    // project file, or with no project files one shared path. It returns the deleted files.
    public IReadOnlyList<string> Clean() {
        var saved = new List<CleanEntry>();
        foreach (var file in Files(Layout.Facts, StateLayout.FactsExtension)) {
            try {
                var facts = FactsCache.Read(file);
                saved.Add(new CleanEntry(file, facts.Project, facts.ProjectFile, WrittenPaths(facts), facts.Written));
            } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
                continue;
            }
        }
        var removed = new List<string>();
        foreach (var entry in saved.Where(entry => IsGone(entry) || IsCovered(entry, saved))) {
            try {
                SafeFile.Delete(entry.File);
                removed.Add(entry.File);
            } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
                continue;
            }
        }
        return removed;
    }

    static string? Only(List<SavedDefinition> found) => found.Count == 1 ? found[0].Name : null;

    static bool IsSame(string one, string other) =>
        PathText.Equal(BlockPath.Full(one), BlockPath.Full(other));

    // The paths are relative to the folder of the root config (decision 11), also with --state. With no config, the folder
    // above State/.
    static string RootOf(RootConfig? root, string folder) => root?.Folder ?? Path.GetDirectoryName(folder) ?? folder;

    List<SavedFacts> ReadFacts() {
        var found = new List<SavedFacts>();
        foreach (var file in Files(Layout.Facts, StateLayout.FactsExtension)) {
            try {
                var read = FactsCache.Read(file);
                var folder = FolderOf(read);
                var facts = read with { Root = Root, Folder = folder, Block = RootConfig.BlockOf(Root, folder) };
                found.Add(new SavedFacts(file, facts, LoadedFacts.Of(Root, facts)));
            } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
                problems.Add(new FactsProblem(Path.GetFileName(file), file, e.Message));
            }
        }
        return found;
    }

    string FolderOf(ProjectFacts facts) => facts.ProjectFile is { Length: > 0 } project
        ? Path.GetDirectoryName(FullPath(project))!
        : FullPath(FactsPaths.FolderOf(Ignored, WrittenPaths(facts)));

    bool IsGone(CleanEntry entry) => entry.ProjectFile is { Length: > 0 } project
        ? !File.Exists(FullPath(project))
        : entry.Paths.Count > 0 && !Directory.Exists(FullPath(FactsPaths.FolderOf(Ignored, entry.Paths)));

    static bool IsCovered(CleanEntry entry, IReadOnlyList<CleanEntry> all) => all.Any(other =>
        other.Written > entry.Written && !string.Equals(other.Project, entry.Project, StringComparison.OrdinalIgnoreCase)
        && (other.ProjectFile is { Length: > 0 } project && entry.ProjectFile is { Length: > 0 } old
            ? PathText.Equal(project, old)
            : other.ProjectFile is null && entry.ProjectFile is null && other.Paths.Intersect(entry.Paths, PathText.Comparer).Any()));

    static List<string> WrittenPaths(ProjectFacts facts) => [.. facts.Files.Where(f => !f.IsGenerated).Select(f => f.Path)];

    List<SavedDefinition> ReadDefinitions() {
        var found = new List<SavedDefinition>();
        var definitions = DefinitionFiles.In(JsonFiles.Default, Layout);
        foreach (var file in Files(Layout.Definitions, StateLayout.DefinitionExtension)) {
            try {
                if (SafeFile.Read(file) is not { } text) {
                    continue;
                }
                var node = JsonFiles.Parse(text);
                if (!DefinitionFiles.IsCurrent(node)) {
                    skipped.Add(new SkippedDefinition(file, DefinitionFiles.VersionOf(node)));
                    continue;
                }
                var entry = DefinitionFiles.Read(JsonFiles.Default, node);
                if (!PathText.Equal(definitions.FileOf(entry.Id), PathText.Full(file))) {
                    throw new FormatException(
                        $"The id {entry.Id} needs the file name {Path.GetFileName(definitions.FileOf(entry.Id))}.");
                }
                found.Add(new SavedDefinition(entry.Id, file, entry.Data));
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

public sealed record SavedFacts(string File, ProjectFacts ProjectFacts, LoadedFacts Loaded);

public sealed record SavedDefinition(string Name, string File, DefinitionData Data);
