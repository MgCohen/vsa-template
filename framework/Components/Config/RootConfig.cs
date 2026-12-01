namespace Umpire.Config;

public sealed class RootConfig {
    public const string StatePathKey = "umpire.state.path";
    public const string BlockPathKey = "umpire.block.path";
    public const string ArchitectureKey = "umpire.architecture";
    public const string DefaultStatePath = "State";

    RootConfig(UmpireConfig config) {
        Config = config;
        Folder = Path.GetDirectoryName(config.FilePath!)!;
    }

    public UmpireConfig Config { get; }

    public string Folder { get; }

    public bool SetsStatePath => Config.Value(StatePathKey) is { Length: > 0 };

    public string StateFolder => Path.GetFullPath(Path.Combine(Folder, StatePath));

    string StatePath => Config.Value(StatePathKey) is { Length: > 0 } path ? path : DefaultStatePath;

    public static RootConfig? Find(string folder) {
        UmpireConfig? topmost = null;
        for (var current = new DirectoryInfo(Path.GetFullPath(folder)); current is not null; current = current.Parent) {
            var config = UmpireConfig.In(current.FullName);
            if (config.FilePath is null) {
                continue;
            }
            if (config.Value(StatePathKey) is { Length: > 0 }) {
                return new RootConfig(config);
            }
            topmost = config;
        }
        return topmost is null ? null : new RootConfig(topmost);
    }

    public static string? StateFolderOf(string folder, string? given) =>
        given is { Length: > 0 } ? Path.GetFullPath(given) : Find(folder)?.StateFolder;

    public static string? BlockFolderOf(UmpireConfig config) {
        if (config.FilePath is not { } file) {
            return null;
        }
        var folder = Path.GetDirectoryName(file)!;
        var path = config.Value(BlockPathKey);
        return Path.GetFullPath(path is { Length: > 0 } ? Path.Combine(folder, path) : folder);
    }

    public static string? ArchitectureOf(UmpireConfig config) =>
        config.Value(ArchitectureKey) is { Length: > 0 } name ? name : null;
}
