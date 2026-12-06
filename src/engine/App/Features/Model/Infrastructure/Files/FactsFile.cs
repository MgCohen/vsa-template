namespace Umpire.CheckModel;

using Facts.Infrastructure.Json;
using Umpire.Config;
using Umpire.Utility;

public static class FactsFile {
    public static bool Save(string file, ProjectFacts facts) => Save(file, new FactsId(facts.Project, facts.Target), facts);

    public static bool Save(string file, FactsId id, ProjectFacts facts) => Write(file, id, facts, keepsTime: false);

    public static bool SaveLibrary(string file, ProjectFacts facts) =>
        Write(file, new FactsId(facts.Project), facts, keepsTime: true);

    public static ProjectFacts Read(string file) => FactsText.Read(TextOf(file));

    public static FactsDocument Document(string file) => FactsText.Document(TextOf(file));

    public static JsonFileRepository<FactsDocument, FactsId> In(string folder) =>
        JsonFiles.Default.In<FactsDocument, FactsId>(folder, StatePaths.Value + StateLayout.FactsExtension, id => id.Name);

    public static bool Save(string file, ProjectFacts facts, string root) =>
        Save(file, root.Length == 0 ? facts : RelativeTo(facts, root));

    public static ProjectFacts RelativeTo(ProjectFacts facts, string root) {
        var from = facts.Root is { Length: > 0 } given ? given : root;
        return facts with {
            Root = BlockPath.Full(root),
            Files = [.. facts.Files.Select(file => file with { Path = PathOf(from, root, file.Path) }).OrderBy(f => f.Path, StringComparer.Ordinal)],
            NotCompiled = [.. facts.NotCompiled.Select(path => PathOf(from, root, path))],
        };
    }

    static string TextOf(string file) => In(FolderOf(file)).TextOf(file)
        ?? throw new FileNotFoundException($"The facts file {file} does not exist.", file);

    static string FolderOf(string file) => Path.GetDirectoryName(Path.GetFullPath(file))!;

    static bool Write(string file, FactsId id, ProjectFacts facts, bool keepsTime) {
        var files = In(FolderOf(file));
        if (!string.Equals(files.FileOf(id), Path.GetFullPath(file), StringComparison.OrdinalIgnoreCase)) {
            throw new ArgumentException($"The facts file {file} does not have the name of its id {id.Name}.", nameof(file));
        }
        var document = FactsWriter.Document(facts, id);
        var before = files.TextOf(file);
        files.KeepsTime = keepsTime;
        files.Add(document);
        files.SaveChangesAsync(CancellationToken.None).GetAwaiter().GetResult();
        return before != FactsText.Write(document);
    }

    static string PathOf(string from, string root, string path) =>
        RelativePath.Of(root, BlockPath.In(from, path)).Replace(Path.DirectorySeparatorChar, '/');
}
