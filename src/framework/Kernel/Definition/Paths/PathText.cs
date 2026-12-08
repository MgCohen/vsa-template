namespace Umpire.IO;

using System.Runtime.InteropServices;

internal static class PathText {
    const string CurrentFolder = "./";
    static readonly char[] separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    static readonly OSPlatform[] caseInsensitivePlatforms = [
        OSPlatform.Windows, OSPlatform.OSX, OSPlatform.Create("IOS"), OSPlatform.Create("TVOS"),
        OSPlatform.Create("WATCHOS"), OSPlatform.Create("MACCATALYST"),
    ];

    public static StringComparison Comparison { get; } = caseInsensitivePlatforms.Any(RuntimeInformation.IsOSPlatform)
        ? StringComparison.OrdinalIgnoreCase
        : StringComparison.Ordinal;

    public static StringComparer Comparer { get; } = Comparison == StringComparison.OrdinalIgnoreCase
        ? StringComparer.OrdinalIgnoreCase
        : StringComparer.Ordinal;

    public static string Of(string relativeTo, string path) {
        var from = Path.GetFullPath(relativeTo);
        var to = Path.GetFullPath(path);
        if (!Equal(Path.GetPathRoot(from), Path.GetPathRoot(to))) {
            return to;
        }
        var fromSegments = from.Split(separators, StringSplitOptions.RemoveEmptyEntries);
        var toSegments = to.Split(separators, StringSplitOptions.RemoveEmptyEntries);
        var common = 0;
        while (common < fromSegments.Length && common < toSegments.Length
            && Equal(fromSegments[common], toSegments[common])) {
            common++;
        }
        var relative = string.Join(
            Path.DirectorySeparatorChar.ToString(),
            Enumerable.Repeat("..", fromSegments.Length - common).Concat(toSegments.Skip(common)));
        if (relative.Length == 0) {
            return ".";
        }
        return common < toSegments.Length && EndsInSeparator(to) ? relative + Path.DirectorySeparatorChar : relative;
    }

    public static string SlashOf(string relativeTo, string path) =>
        Of(relativeTo, path).Replace(Path.DirectorySeparatorChar, '/');

    public static string Normal(string folder) {
        var path = folder.Replace('\\', '/');
        while (path.StartsWith(CurrentFolder, StringComparison.Ordinal)) {
            path = path.Substring(CurrentFolder.Length);
        }
        return path.Trim('/');
    }

    public static string[] FoldersOf(string path) {
        var segments = path.Split(separators);
        return [.. segments.Take(segments.Length - 1)];
    }

    public static bool IsInSlashFolder(string path, string folder) =>
        path.StartsWith(folder.TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase);

    public static string? Aliased(string path, string folder, string target) {
        var from = folder.TrimEnd('/');
        if (from.Length > 0 && !IsInSlashFolder(path, from)) {
            return null;
        }
        var rest = from.Length == 0 ? path : path.Substring(from.Length + 1);
        return target.Length == 0 ? rest : $"{target.TrimEnd('/')}/{rest}";
    }

    public static bool IsOutside(string relative) =>
        Path.IsPathRooted(relative)
        || relative == ".."
        || separators.Any(separator => relative.StartsWith(".." + separator, StringComparison.Ordinal));

    public static bool IsUnder(string folder, string path) => !IsOutside(Of(folder, path));

    public static bool Equal(string? one, string? other) => string.Equals(one, other, Comparison);

    public static string Full(string path) {
        var full = Path.GetFullPath(path);
        return full == Path.GetPathRoot(full) ? full : full.TrimEnd(separators);
    }

    public static bool IsAtOrUnder(string path, string folder) =>
        Equal(path, folder)
        || separators.Any(separator => path.StartsWith(folder.TrimEnd(separators) + separator, Comparison));

    static bool EndsInSeparator(string path) => path.Length > 0 && separators.Contains(path[path.Length - 1]);
}
