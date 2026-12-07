namespace Umpire.IO;

internal sealed class IgnoredFolders(string artifacts) {
    public const string ArtifactsKey = "umpire.paths.artifacts";
    public const string DefaultArtifacts = "artifacts";
    static readonly string[] buildOutput = ["bin", "obj"];

    public static IgnoredFolders Default { get; } = new(DefaultArtifacts);

    public static bool IsBuildOutput(string folderName) =>
        buildOutput.Contains(folderName, StringComparer.OrdinalIgnoreCase);

    public static bool IsInBuildOutput(string path) => PathText.FoldersOf(Slashed(path)).Any(IsBuildOutput);

    public bool IsName(string folderName) =>
        IsBuildOutput(folderName)
        || folderName.StartsWith(".", StringComparison.Ordinal)
        || folderName.EndsWith("~", StringComparison.Ordinal)
        || folderName.Equals(artifacts, StringComparison.OrdinalIgnoreCase);

    public bool Contains(string path) => PathText.FoldersOf(Slashed(path)).Any(IsName);

    static string Slashed(string path) => path.Replace('\\', '/');
}
