namespace Operations.Infrastructure;

using Umpire.Config;

public sealed record CheckSettings(
    IReadOnlyList<string> References, IReadOnlyList<string> IgnoredFolders, bool ProjectChecks, string? State = null) {
    public string? Root { get; init; }

    public IReadOnlyList<string> Configs { get; init; } = [];

    public IReadOnlyList<string> Definitions { get; init; } = [];

    public static CheckSettings Of(
        string folder, string references, string ignoredFolders, bool? projectChecks, string definitions = "") {
        var config = Config(folder);
        var root = config.FilePath is { } file ? Path.GetDirectoryName(file)! : Path.GetFullPath(folder);
        var options = CheckOptions.Of(config);
        var given = Folders(references, Directory.GetCurrentDirectory());
        var ignored = UmpireConfig.List(ignoredFolders);
        return new CheckSettings(
            given.Count > 0 ? given : Folders(options.References, root),
            ignored.Count > 0 ? ignored : options.IgnoredFolderList,
            projectChecks ?? options.ProjectChecks,
            ConfiguredState(folder)) {
            Root = RootOf(folder)?.Folder,
            Configs = [.. new[] { config.FilePath, RootOf(folder)?.Config.FilePath }.OfType<string>()],
            Definitions = Folders(definitions, Directory.GetCurrentDirectory()),
        };
    }

    static string? ConfiguredState(string folder) => RootOf(folder)?.StateFolder;

    static RootConfig? RootOf(string folder) {
        try {
            return RootConfig.Find(folder);
        } catch (Exception e) when (e is not OperationCanceledException) {
            return null;
        }
    }

    static IReadOnlyList<string> Folders(string? list, string root) =>
        [.. UmpireConfig.List(list).Select(folder => Path.GetFullPath(Path.Combine(root, folder)))];

    static UmpireConfig Config(string folder) {
        try {
            return UmpireConfig.Find(folder);
        } catch (Exception e) when (e is not OperationCanceledException) {
            return UmpireConfig.Empty;
        }
    }
}
