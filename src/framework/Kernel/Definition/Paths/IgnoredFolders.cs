namespace Umpire.IO;

internal sealed class IgnoredFolders(string root, IReadOnlyList<string> list, string artifacts) {
    public const string ListKey = "umpire.check.ignored_folders";
    public const string ArtifactsKey = "umpire.paths.artifacts";
    public const string DefaultArtifacts = "artifacts";
    const string CurrentFolder = ".";
    const string ParentFolder = "..";
    static readonly string[] buildOutput = ["bin", "obj"];
    readonly string[] list = [.. list.Select(folder => InRoot(root, folder)).Where(folder => folder.Length > 0)];

    public static IgnoredFolders Default { get; } = Of(CurrentFolder, []);

    public static IgnoredFolders Of(string root, IReadOnlyList<string> list) => new(root, list, DefaultArtifacts);

    public static bool IsBuildOutput(string folderName) =>
        buildOutput.Contains(folderName, StringComparer.OrdinalIgnoreCase);

    public static bool IsInBuildOutput(string path) => PathText.FoldersOf(Slashed(path)).Any(IsBuildOutput);

    public IgnoredFolders With(IReadOnlyList<string> more) => new(root, [.. list, .. more], artifacts);

    public bool IsName(string folderName) =>
        IsBuildOutput(folderName)
        || (folderName.StartsWith(CurrentFolder, StringComparison.Ordinal)
            && folderName is not (CurrentFolder or ParentFolder))
        || folderName.EndsWith("~", StringComparison.Ordinal)
        || folderName.Equals(artifacts, StringComparison.OrdinalIgnoreCase);

    public bool Contains(string path) {
        var relative = Relative(path);
        return !PathText.IsOutside(relative) && (IsInList(relative) || PathText.FoldersOf(relative).Any(IsName));
    }

    public bool ContainsFolder(string folder) => Contains(Relative(folder).TrimEnd('/') + "/");

    static string Slashed(string path) => path.Replace('\\', '/');

    static string InRoot(string root, string folder) {
        if (!Path.IsPathRooted(folder)) {
            return PathText.Normal(folder);
        }
        var relative = PathText.Of(root, folder);
        return PathText.IsOutside(relative) ? "" : PathText.Normal(relative);
    }

    string Relative(string path) => Slashed(Path.IsPathRooted(path) ? PathText.Of(root, path) : path);

    bool IsInList(string relative) => list.Any(folder =>
        relative.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase)
        || relative.Equals(folder, StringComparison.OrdinalIgnoreCase));
}
