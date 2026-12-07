namespace Umpire.CheckModel;

using Umpire.IO;

public static class BlockPath {
    public static string Full(string path) => PathText.Full(path);

    public static string Of(string folder, string file) => IsUnder(folder, file)
        ? PathText.SlashOf(folder, Full(file))
        : Full(file).Replace('\\', '/');

    public static bool IsUnder(string folder, string file) =>
        Full(file).StartsWith(Prefix(folder), PathText.Comparison);

    public static string In(string folder, string path) => Path.IsPathRooted(path) ? Full(path) : Full(Path.Combine(folder, path));

    static string Prefix(string folder) =>
        Full(folder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
}
