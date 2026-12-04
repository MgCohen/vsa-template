namespace Umpire.CheckModel;

using System.Text;
using Umpire.Utility;

public static class StampFiles {
    public const string Extension = ".stamp";
    const string RootName = "root";
    const string RootPath = ".";
    const char Separator = '/';
    const char NameSeparator = '.';
    const char Replacement = '_';
    const string HashSeparator = "-";
    const int HashLength = 8;
    const string NotInNames = "<>:\"|?*\\";

    public static string PathOf(string root, string block) =>
        RelativePath.Of(root, block).Replace('\\', Separator).TrimEnd(Separator);

    public static string FileName(string path) => path == RootPath ? RootName + Extension
        : IsPlain(path) ? Dotted(path) + Extension
        : Dotted(path) + HashSeparator + ShortHash(path) + Extension;

    static bool IsPlain(string path) =>
        path != RootName && path.All(c => char.IsLetterOrDigit(c) || c == Separator || c == Replacement || c == '-' || c == ' ');

    static string Dotted(string path) =>
        new string(path.Select(c => c == Separator ? NameSeparator : IsNameChar(c) ? c : Replacement).ToArray());

    static bool IsNameChar(char c) => !char.IsControl(c) && NotInNames.IndexOf(c) < 0;

    static string ShortHash(string path) =>
        PlatformPolyfills.Sha256Hex(Encoding.UTF8.GetBytes(path)).Substring(0, HashLength).ToLowerInvariant();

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
