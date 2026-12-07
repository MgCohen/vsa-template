namespace Umpire.Utility;

internal static class BuildOutput {
    const string ArtifactsFolder = "artifacts";
    static readonly string[] folders = ["obj", "bin"];
    static readonly char[] separators = ['/', '\\'];

    public static bool IsFolder(string name) => folders.Contains(name, StringComparer.OrdinalIgnoreCase);

    public static bool IsIgnored(string folderName) =>
        IsFolder(folderName)
        || folderName.StartsWith(".", StringComparison.Ordinal)
        || folderName.EndsWith("~", StringComparison.Ordinal)
        || folderName.Equals(ArtifactsFolder, StringComparison.OrdinalIgnoreCase);

    public static bool Contains(string path) {
        var segments = path.Split(separators);
        return segments.Take(segments.Length - 1).Any(IsFolder);
    }
}
