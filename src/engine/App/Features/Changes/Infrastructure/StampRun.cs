namespace Changes.Infrastructure;

using Operations.Infrastructure;
using Umpire.Utility;

public static class StampRun {
    const string ListSeparator = ";";

    public static string Of(string run, string root, RunOptions options) => string.Join("|", [
        run,
        string.Join(ListSeparator, options.References.Select(folder => Relative(root, folder))),
        options.SourceRoot is { } source ? Relative(root, source) : "",
        string.Join(ListSeparator, options.IgnoredFolders),
        options.ProjectChecks.ToString(),
    ]);

    static string Relative(string root, string path) => RelativePath.Of(root, path).Replace('\\', '/');
}
