namespace Changes.Infrastructure;

using Operations.Infrastructure;
using Umpire.IO;

public static class StampRun {
    const string ListSeparator = ";";

    public static string Of(string run, string root, RunOptions options) => string.Join("|", [
        run,
        string.Join(ListSeparator, options.References.Select(folder => PathText.SlashOf(root, folder))),
        string.Join(ListSeparator, options.IgnoredFolders),
        options.ProjectChecks.ToString(),
    ]);
}
