namespace Umpire.IO;

internal sealed class IgnoredFolders(string root, IReadOnlyList<string> list, string artifacts) {
    public const string ArtifactsKey = "umpire.paths.artifacts";
    public const string DefaultArtifacts = "artifacts";
    const string CurrentFolder = ".";
    const string ParentFolder = "..";
    static readonly string[] buildOutput = ["bin", "obj"];
    readonly IReadOnlyList<string> given = list;
    readonly string[] listed = [.. list.Select(folder => Listed(root, folder)).OfType<string>()];

    public static IgnoredFolders Default { get; } = new(CurrentFolder, [], DefaultArtifacts);

    public static IReadOnlyList<string> DefaultList { get; } = ["Library", "Packages"];

    public static bool IsBuildOutput(string folderName) =>
        buildOutput.Contains(folderName, StringComparer.OrdinalIgnoreCase);

    public static bool IsInBuildOutput(string path) => PathText.FoldersOf(Slashed(path)).Any(IsBuildOutput);

    public IgnoredFolders At(string folder) => new(folder, given, artifacts);

    public bool IsName(string folderName) =>
        IsBuildOutput(folderName)
        || (folderName.StartsWith(CurrentFolder, StringComparison.Ordinal)
            && folderName is not (CurrentFolder or ParentFolder))
        || folderName.EndsWith("~", StringComparison.Ordinal)
        || folderName.Equals(artifacts, StringComparison.OrdinalIgnoreCase);

    public bool Contains(string path) {
        var relative = Relative(path);
        return IsListed(path) || (!PathText.IsOutside(relative) && PathText.FoldersOf(relative).Any(IsName));
    }

    public bool ContainsFolder(string folder) => Contains(Relative(folder).TrimEnd('/') + "/");

    static bool HasDrive(string folder) => folder.Length > 1 && folder[1] == ':';

    static string Slashed(string path) => path.Replace('\\', '/');

    static string? Listed(string root, string folder) {
        var path = HasDrive(folder) ? folder : PathText.Normal(folder);
        return path is "" or CurrentFolder ? null : PathText.Full(Path.Combine(root, path));
    }

    string Relative(string path) => Slashed(Path.IsPathRooted(path) ? PathText.Of(root, path) : path);

    bool IsListed(string path) {
        if (listed.Length == 0) {
            return false;
        }
        var full = PathText.Full(Path.Combine(root, path));
        return listed.Any(folder => PathText.IsAtOrUnder(full, folder));
    }
}
