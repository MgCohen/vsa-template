namespace Umpire.CheckModel;

using System.Text;
using System.Text.Json;
using Facts.Infrastructure.Json;
using Umpire.Config;
using Umpire.Utility;

public static class StampFiles {
    public const string Extension = StateLayout.StampExtension;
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

    public static string FileName(string path) => NameOf(path) + Extension;

    public static string NameOf(string path) => path == RootPath ? RootName
        : IsPlain(path) ? Dotted(path)
        : Dotted(path) + HashSeparator + ShortHash(path);

    public static JsonFileRepository<StampRecord, string> In(JsonFiles files, string folder) =>
        files.In<StampRecord, string>(folder, Extension, NameOf);

    public static StampRecord? Read(JsonFileRepository<StampRecord, string> stamps, string path) {
        try {
            return stamps.GetAsync(path, CancellationToken.None).GetAwaiter().GetResult();
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) {
            return null;
        }
    }

    public static string Write(JsonFileRepository<StampRecord, string> stamps, StampRecord stamp) {
        stamps.Add(stamp);
        stamps.SaveChangesAsync(CancellationToken.None).GetAwaiter().GetResult();
        return stamps.FileOf(stamp.Id);
    }

    public static IReadOnlyList<string> Clean(JsonFileRepository<StampRecord, string> stamps, string root) {
        IReadOnlyList<string> files;
        try {
            files = stamps.Files;
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return [];
        }
        return [.. files.Where(file => IsGone(stamps, file, root) && Deleted(file))];
    }

    static bool IsGone(JsonFileRepository<StampRecord, string> stamps, string file, string root) {
        try {
            return stamps.Read(file) is not { } stamp || !Directory.Exists(BlockPath.In(root, stamp.Id));
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return false;
        }
    }

    static bool Deleted(string file) {
        try {
            if (!File.Exists(file)) {
                return false;
            }
            SafeFile.Delete(file);
            return true;
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return false;
        }
    }

    static bool IsPlain(string path) =>
        path != RootName && path.All(c => char.IsLetterOrDigit(c) || c == Separator || c == Replacement || c == '-' || c == ' ');

    static string Dotted(string path) =>
        new string(path.Select(c => c == Separator ? NameSeparator : IsNameChar(c) ? c : Replacement).ToArray());

    static bool IsNameChar(char c) => !char.IsControl(c) && NotInNames.IndexOf(c) < 0;

    static string ShortHash(string path) =>
        PlatformPolyfills.Sha256Hex(Encoding.UTF8.GetBytes(path)).Substring(0, HashLength).ToLowerInvariant();
}
