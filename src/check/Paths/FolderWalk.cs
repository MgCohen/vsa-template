namespace Umpire.IO;

internal static class FolderWalk {
    public static IEnumerable<string> Up(string start) {
        for (var folder = new DirectoryInfo(Path.GetFullPath(start)); folder is not null; folder = folder.Parent) {
            yield return folder.FullName;
        }
    }

    public static string? FindFile(string start, string name) =>
        Up(start).Select(folder => Path.Combine(folder, name)).FirstOrDefault(File.Exists);

    public static string? FindFolder(string start, Func<string, bool> isMatch) => Up(start).FirstOrDefault(isMatch);
}
