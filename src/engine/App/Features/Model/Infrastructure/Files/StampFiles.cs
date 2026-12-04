namespace Umpire.CheckModel;

using Umpire.Utility;

public static class StampFiles {
    public const string Extension = ".stamp";
    const string RootName = "root";
    const string RootPath = ".";

    public static string PathOf(string root, string block) {
        var relative = RelativePath.Of(root, block).Replace('\\', '/').TrimEnd('/');
        return relative.Length == 0 ? RootPath : relative;
    }

    public static string FileName(string path) => (path == RootPath ? RootName : path.Replace('/', '.')) + Extension;

    public static StampRecord? Read(string file) {
        try {
            return File.Exists(file) ? JsonReader.Read<StampRecord>(StateFile.Read(file)) : null;
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
            return null;
        }
    }

    public static string Write(string file, StampRecord stamp) {
        StateFile.Save(file, JsonWriter.Write(stamp));
        return file;
    }

    public static IReadOnlyList<string> Clean(string folder, string root) {
        var removed = new List<string>();
        if (!Directory.Exists(folder)) {
            return removed;
        }
        foreach (var file in Directory.GetFiles(folder, "*" + Extension)) {
            if (Read(file) is { } stamp && !Directory.Exists(BlockPath.In(root, stamp.Path)) && Delete(file)) {
                removed.Add(file);
            }
        }
        return removed;
    }

    static bool Delete(string file) {
        try {
            File.Delete(file);
            return true;
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return false;
        }
    }
}
