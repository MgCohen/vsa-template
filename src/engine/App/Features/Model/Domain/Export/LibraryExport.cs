namespace Umpire.CheckModel.Export;

public static class LibraryExport {
    public const string MappedRoot = "/_/";

    public static ProjectFacts Of(
        string project, string root, IReadOnlyList<CompiledFile> files, FileMark? source, Func<string, string>? pathOf = null) {
        var mapped = files.Select(file => new CompiledFile(
            (pathOf ?? Same)(BlockPath.In(root, file.Path)).Replace('\\', '/'), false,
            [.. file.Types.Select(type => type with { Content = type.Content with { Members = [], MutableMembers = [] }, References = [] })]));
        var merged = mapped.GroupBy(f => f.Path).Select(g => g.First() with { Types = [.. g.SelectMany(f => f.Types)] });
        return FactsRows.Of(project, [.. merged]) with { Source = source };
    }

    static string Same(string path) => path;
}
