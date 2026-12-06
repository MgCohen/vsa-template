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
        files.In<StampRecord, string>(folder, StatePaths.Value + Extension, NameOf);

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
        List<StampRecord> gone;
        try {
            gone = stamps.ListAsync(stamp => !Directory.Exists(BlockPath.In(root, stamp.Id)), CancellationToken.None)
                .GetAwaiter().GetResult();
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) {
            return [];
        }
        foreach (var stamp in gone) {
            stamps.Remove(stamp);
        }
        try {
            stamps.SaveChangesAsync(CancellationToken.None).GetAwaiter().GetResult();
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return [];
        }
        return [.. gone.Select(stamp => stamps.FileOf(stamp.Id))];
    }

    static bool IsPlain(string path) =>
        path != RootName && path.All(c => char.IsLetterOrDigit(c) || c == Separator || c == Replacement || c == '-' || c == ' ');

    static string Dotted(string path) =>
        new string(path.Select(c => c == Separator ? NameSeparator : IsNameChar(c) ? c : Replacement).ToArray());

    static bool IsNameChar(char c) => !char.IsControl(c) && NotInNames.IndexOf(c) < 0;

    static string ShortHash(string path) =>
        PlatformPolyfills.Sha256Hex(Encoding.UTF8.GetBytes(path)).Substring(0, HashLength).ToLowerInvariant();
}
