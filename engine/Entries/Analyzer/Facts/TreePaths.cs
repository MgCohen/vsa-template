namespace UmpireEngine;

// The full path of a source file of the compilation. Unity gives the compiler paths relative to the project root, which is
// the working folder of the compiler process. A relative path that names a file in the working folder is a source file;
// another relative path is the hint path of a source generator (no file on disk).
static class TreePaths {
    public static string? Source(string path) => Source(path, Directory.GetCurrentDirectory());

    public static string? Source(string path, string workingFolder) {
        if (path.Length == 0) {
            return null;
        }
        if (Path.IsPathRooted(path)) {
            return Path.GetFullPath(path);
        }
        var full = Path.GetFullPath(Path.Combine(workingFolder, path));
        return File.Exists(full) ? full : null;
    }
}
