namespace Umpire.Config;

internal sealed class RootConfig {
    public const string StatePathKey = "umpire.paths.state";
    public const string ArchitectureKey = "umpire.architecture";
    public const string DefaultStatePath = "State";

    RootConfig(UmpireConfig config) {
        Config = config;
        Folder = Path.GetDirectoryName(config.FilePath!)!;
    }

    public UmpireConfig Config { get; }

    public string Folder { get; }

    public bool SetsStatePath => Config.Value(StatePathKey) is { Length: > 0 };

    public StatePaths Paths => StatePaths.Of(Config);

    public string StateFolder => Path.GetFullPath(Path.Combine(Folder, StatePath));

    string StatePath => Config.Value(StatePathKey) is { Length: > 0 } path ? path : Paths.State;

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

    public static RootConfig? OwnerOf(string stateFolder) {
        var full = Trimmed(Path.GetFullPath(stateFolder));
        return Path.GetDirectoryName(full) is { } parent && Find(parent) is { } owner
            && string.Equals(Trimmed(owner.StateFolder), full, StringComparison.OrdinalIgnoreCase)
            ? owner
            : null;
    }

    public static string? StateFolderOf(string folder, string? given) =>
        given is { Length: > 0 } ? Path.GetFullPath(given) : Find(folder)?.StateFolder;

    // The nearest .umpireconfig of a compilation with no additional file (T1, P-5): the search goes up from the common
    // folder of the source folders. The block root is the folder of that file.
    public static string? NearestFile(IEnumerable<string> sourceFolders) {
        var folders = sourceFolders.Select(Path.GetFullPath).Select(f => f.TrimEnd('/', '\\')).ToList();
        if (folders.Count == 0) {
            return null;
        }
        var common = folders[0];
        while (common.Length > 0 && !folders.All(f => IsSameOrUnder(common, f))) {
            common = Path.GetDirectoryName(common) ?? "";
        }
        return UmpireConfig.Find(common.Length > 0 ? common : folders[0]).FilePath;
    }

    public static string BlockOf(string root, string folder) {
        var top = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        for (var current = new DirectoryInfo(Path.GetFullPath(folder)); current is not null; current = current.Parent) {
            var path = current.FullName.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!IsSameOrUnder(top, path)) {
                break;
            }
            if (File.Exists(Path.Combine(path, UmpireConfig.FileName))) {
                return path.Length == top.Length ? "." : path.Substring(top.Length + 1).Replace(Path.DirectorySeparatorChar, '/');
            }
        }
        return ".";
    }

    public static string ReadText(string file) => File.ReadAllText(file);
    public static string? DefinitionNameOf(UmpireConfig config) =>
        config.Value(ArchitectureKey) is { Length: > 0 } name ? name : null;

    static string Trimmed(string folder) => folder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    static bool IsSameOrUnder(string folder, string path) =>
        string.Equals(folder, path, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(folder + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}