namespace Umpire.Config;

using Umpire.IO;

internal sealed class RootConfig {
    public const string ArchitectureKey = "umpire.architecture";
    public const string DefaultStatePath = "State";

    RootConfig(UmpireConfig config) {
        Config = config;
        Folder = Path.GetDirectoryName(config.FilePath!)!;
    }

    public static ConfigKey Paths { get; } = new("umpire.paths");

    public static ConfigKey Check { get; } = new("umpire.check");

    public static ConfigKeys CheckKeys { get; } = new(Paths, Check);

    public UmpireConfig Config { get; }

    public string Folder { get; }

    public bool SetsStatePath => StatePaths.State is { Length: > 0 };

    public StatePaths StatePaths => StatePaths.Of(Config);

    public string Artifacts => StatePaths.Artifacts is { Length: > 0 } path
        ? Path.GetFileName(PathText.Normal(path))
        : IgnoredFolders.DefaultArtifacts;

    public string StateFolder => Path.GetFullPath(Path.Combine(Folder, StatePath));

    string StatePath => StatePaths.State is { Length: > 0 } path ? path : DefaultStatePath;

    public static RootConfig? Find(string folder) {
        UmpireConfig? topmost = null;
        foreach (var current in FolderWalk.Up(folder)) {
            var config = UmpireConfig.In(current);
            if (config.FilePath is null) {
                continue;
            }
            if (StatePaths.Of(config).State is { Length: > 0 }) {
                return new RootConfig(config);
            }
            topmost = config;
        }
        return topmost is null ? null : new RootConfig(topmost);
    }

    public static IgnoredFolders IgnoredIn(string folder, IReadOnlyList<string>? list = null) =>
        new(folder, list ?? [], Find(folder)?.Artifacts ?? IgnoredFolders.DefaultArtifacts);

    public static RootConfig? OwnerOf(string stateFolder) {
        var full = PathText.Full(stateFolder);
        return Path.GetDirectoryName(full) is { } parent && Find(parent) is { } owner
            && PathText.Equal(PathText.Full(owner.StateFolder), full)
            ? owner
            : null;
    }

    public static string? StateFolderOf(string folder, string? given) =>
        given is { Length: > 0 } ? Path.GetFullPath(given) : Find(folder)?.StateFolder;

    public static string? NearestFile(IEnumerable<string> sourceFolders) {
        var folders = sourceFolders.Select(PathText.Full).ToList();
        if (folders.Count == 0) {
            return null;
        }
        return UmpireConfig.Find(CommonFolderBelowRoot(folders) ?? folders[0]).FilePath;
    }

    public static string BlockOf(string root, string folder) {
        var top = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var block = FolderWalk.Up(folder)
            .Select(path => path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
            .TakeWhile(path => PathText.IsAtOrUnder(path, top))
            .FirstOrDefault(path => File.Exists(Path.Combine(path, UmpireConfig.FileName)));
        return block is null ? "." : PathText.SlashOf(root, block);
    }

    public static string ReadText(string file) => File.ReadAllText(file);
    public static string? DefinitionNameOf(UmpireConfig config) =>
        config.Value(ArchitectureKey) is { Length: > 0 } name ? name : null;

    static string? CommonFolderBelowRoot(List<string> folders) {
        var common = FolderWalk.FindFolder(folders[0], folder => folders.All(f => PathText.IsAtOrUnder(f, folder)));
        return common is null || PathText.Equal(Path.GetPathRoot(common) ?? "", common) ? null : common;
    }
}