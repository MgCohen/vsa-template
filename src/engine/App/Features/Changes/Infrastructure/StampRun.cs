namespace Changes.Infrastructure;

using Operations.Infrastructure;
using Umpire.IO;

public static class StampRun {
    const string ListSeparator = ";";

    public static string Of(string run, string root, RunOptions options) => string.Join("|", [
        run,
        string.Join(ListSeparator, options.References.Select(folder => Relative(root, folder))),
        string.Join(ListSeparator, options.IgnoredFolders),
        options.ProjectChecks.ToString(),
    ]);

    static string Relative(string root, string path) => PathText.Of(root, path).Replace('\\', '/');
}
