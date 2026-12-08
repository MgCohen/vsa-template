namespace Facts.Infrastructure;

using Umpire.CheckModel;
using Umpire.IO;

public static class DiskFiles {
    const string Sources = "*.cs";

    public static FileMark Mark(string block, string file) {
        var path = BlockPath.Of(block, file);
        if (Directory.Exists(file)) {
            return new FileMark(path, FolderHash(file), 0);
        }
        if (!File.Exists(file)) {
            return new FileMark(path, "", 0);
        }
        var modified = File.GetLastWriteTimeUtc(file).Ticks;
        return new FileMark(path, FileHash.OfFile(file), modified);
    }

    public static bool IsCurrent(FileMark mark, string block) {
        var file = BlockPath.In(block, mark.Path);
        try {
            if (Directory.Exists(file)) {
                return FolderHash(file) == mark.Hash;
            }
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return false;
        }
        return mark.IsAbsent ? !File.Exists(file) : IsCurrent(file, mark.Hash, mark.Modified);
    }

    public static bool IsCurrent(string path, string hash, long modified) {
        try {
            var file = new FileInfo(path);
            return file.Exists && (file.LastWriteTimeUtc.Ticks == modified || FileHash.OfFile(path) == hash);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return false;
        }
    }

    public static bool IsNewer(string path, long ticks) {
        try {
            var file = new FileInfo(path);
            return file.Exists && file.LastWriteTimeUtc.Ticks > ticks;
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) {
            return true;
        }
    }

    static string FolderHash(string folder) => FileHash.OfText(
        string.Join("|", Files(folder, IgnoredFolders.Default).OrderBy(f => f, StringComparer.Ordinal)));

    static IEnumerable<string> Files(string folder, IgnoredFolders ignored) =>
        Directory.GetFiles(folder, Sources).Select(Path.GetFileName)
            .Concat(Directory.GetDirectories(folder).Where(d => !ignored.IsName(Path.GetFileName(d)))
                .SelectMany(d => Files(d, ignored).Select(f => Path.GetFileName(d) + "/" + f)));
}
