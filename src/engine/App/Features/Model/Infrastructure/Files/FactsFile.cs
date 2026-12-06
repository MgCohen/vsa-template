namespace Umpire.CheckModel;

using Umpire.Utility;

public static class FactsFile {
    public static bool Save(string file, ProjectFacts facts) => Save(file, new FactsId(facts.Project, facts.Target), facts);

    public static bool Save(string file, FactsId id, ProjectFacts facts) =>
        StateFile.Save(file, FactsText.Write(facts, id), touch: true);

    public static bool SaveLibrary(string file, ProjectFacts facts) =>
        StateFile.Save(file, FactsText.Write(facts, new FactsId(facts.Project)));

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

    static string PathOf(string from, string root, string path) =>
        RelativePath.Of(root, BlockPath.In(from, path)).Replace(Path.DirectorySeparatorChar, '/');
}
