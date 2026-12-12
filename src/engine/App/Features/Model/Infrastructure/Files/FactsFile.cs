namespace Umpire.CheckModel;

using Facts.Infrastructure.Json;
using Umpire.Config;
using Umpire.Vsa.Infrastructure;
using Umpire.IO;

public static class FactsFile {
    public static bool Save(string file, FactsId id, ProjectFacts facts) {
        var files = In(FolderOf(file));
        if (!PathText.Equal(files.FileOf(id), PathText.Full(file))) {
            throw new ArgumentException(
                $"The facts file {file} does not have the name of its id {id.Name}.", nameof(file));
        }
        return SafeFile.Write(file, FactsText.Write(FactsWriter.Document(facts, id)), touches: true);
    }

    public static bool SaveLibrary(string file, ProjectFacts facts) =>
        SafeFile.Write(file, FactsText.Write(FactsWriter.Document(facts, new FactsId(facts.Project))), touches: false);

    public static ProjectFacts Read(string file) => FactsText.Read(TextOf(file));

    public static FactsDocument Document(string file) => FactsText.Document(TextOf(file));

    public static JsonFileRepository<FactsDocument, FactsId> In(string folder) =>
        JsonFiles.Default.In<FactsDocument, FactsId>(folder, StateLayout.FactsExtension, id => id.Name);

    public static ProjectFacts RelativeTo(ProjectFacts facts, string root) {
        var from = facts.Root is { Length: > 0 } given ? given : root;
        return facts with {
            Root = BlockPath.Full(root),
            Files = [.. facts.Files.Select(file => file with { Path = PathOf(from, root, file.Path) }).OrderBy(f => f.Path, StringComparer.Ordinal)],
            Types = [.. facts.Types.Select(type => type with { Paths = [.. type.Paths.Select(path => PathOf(from, root, path)).OrderBy(p => p, StringComparer.Ordinal)] })],
            NotCompiled = [.. facts.NotCompiled.Select(path => PathOf(from, root, path))],
        };
    }

    static string TextOf(string file) => SafeFile.Read(file)
        ?? throw new FileNotFoundException($"The facts file {file} does not exist.", file);

    static string FolderOf(string file) => Path.GetDirectoryName(Path.GetFullPath(file))!;

    static string PathOf(string from, string root, string path) =>
        PathText.SlashOf(root, BlockPath.In(from, path));
}
