namespace Umpire.Config;

using Umpire.IO;

internal static class FactsPaths {
    public static string FolderOf(IEnumerable<string> paths) {
        var folders = paths.Where(IsOwn).Select(FolderPartsOf).ToList();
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

    static bool IsOwn(string path) => !Path.IsPathRooted(path) && !path.StartsWith("../", StringComparison.Ordinal)
        && !path.Split('/').Any(part => part.EndsWith("~", StringComparison.Ordinal));

    static string[] FolderPartsOf(string path) {
        var parts = path.Split('/');
        return [.. parts.Take(parts.Length - 1)];
    }
}
