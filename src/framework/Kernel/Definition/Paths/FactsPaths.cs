namespace Umpire.Config;

using Umpire.IO;

internal static class FactsPaths {
    public static string FolderOf(string root, IEnumerable<string> paths) {
        var ignored = RootConfig.IgnoredIn(root);
        var folders = paths.Where(path => IsOwn(path, ignored)).Select(PathText.FoldersOf).ToList();
        if (folders.Count == 0) {
            return "";
        }
        var common = folders[0];
        foreach (var folder in folders.Skip(1)) {
            var length = 0;
            while (length < common.Length && length < folder.Length
                && string.Equals(common[length], folder[length], PathText.Comparison)) {
                length++;
            }
            common = [.. common.Take(length)];
        }
        return string.Join("/", common);
    }

    static bool IsOwn(string path, IgnoredFolders ignored) =>
        !Path.IsPathRooted(path) && !path.StartsWith("../", StringComparison.Ordinal) && !ignored.Contains(path);
}
