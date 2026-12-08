namespace Operations.Infrastructure;

using Umpire.Config;

public sealed record CheckSettings(
    IReadOnlyList<string> References, IReadOnlyList<string> IgnoredFolders, bool ProjectChecks, string? State = null) {
    public const string ReferencesKey = "umpire.check.references";
    public const string IgnoredFoldersKey = "umpire.check.ignored_folders";
    public const string ProjectChecksKey = "umpire.check.project_checks";
    static readonly char[] ListSeparators = [',', ';'];
    static readonly string[] Off = ["false", "0", "no", "off"];

    public string? Root { get; init; }

    public IReadOnlyList<string> Configs { get; init; } = [];

    public IReadOnlyList<string> Definitions { get; init; } = [];

    public static CheckSettings Of(
        string folder, string references, string ignoredFolders, bool? projectChecks, string definitions = "") {
        var config = Config(folder);
        var root = config.FilePath is { } file ? Path.GetDirectoryName(file)! : Path.GetFullPath(folder);
        var given = Folders(references, Directory.GetCurrentDirectory());
        var ignored = List(ignoredFolders);
        return new CheckSettings(
            given.Count > 0 ? given : Folders(config.Value(ReferencesKey), root),
            ignored.Length > 0 ? ignored : List(config.Value(IgnoredFoldersKey)),
            projectChecks ?? IsOn(config.Value(ProjectChecksKey)),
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

    static bool IsOn(string? value) => !Off.Contains(value ?? "", StringComparer.OrdinalIgnoreCase);

    static IReadOnlyList<string> Folders(string? list, string root) =>
        [.. List(list).Select(folder => Path.GetFullPath(Path.Combine(root, folder)))];

    static string[] List(string? list) =>
        list is null ? [] : [.. list.Split(ListSeparators).Select(item => item.Trim()).Where(item => item.Length > 0)];

    static UmpireConfig Config(string folder) {
        try {
            return UmpireConfig.Find(folder);
        } catch (Exception e) when (e is not OperationCanceledException) {
            return UmpireConfig.Empty;
        }
    }
}
