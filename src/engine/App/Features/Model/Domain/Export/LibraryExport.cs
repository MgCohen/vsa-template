namespace Umpire.CheckModel.Export;

public static class LibraryExport {
    public const string MappedRoot = "/_/";

    public static ProjectFacts Of(ProjectFacts project, FileMark? source, Func<string, string>? pathOf = null) {
        var loaded = LoadedFacts.Of("", project);
        var files = project.Files.Select(file => new FileFacts(
            (pathOf ?? Same)(loaded.FileOf(file)).Replace('\\', '/'), false,
            [.. file.Types.Select(type => type with { Content = type.Content with { Members = [], MutableMembers = [] }, References = [] })]));
        return ProjectFacts.Of(project.Project, files.GroupBy(f => f.Path).Select(g => g.First() with { Types = [.. g.SelectMany(f => f.Types)] }))
            with { Source = source };
    }

    static string Same(string path) => path;
}
