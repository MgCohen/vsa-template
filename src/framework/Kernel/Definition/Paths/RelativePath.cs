namespace Umpire.Utility;

using Umpire.IO;

internal static class RelativePath {
    public static StringComparison Comparison => PathText.Comparison;

    public static string Of(string relativeTo, string path) => PathText.Of(relativeTo, path);

    public static bool IsOutside(string relative) => PathText.IsOutside(relative);

    public static bool IsUnder(string folder, string path) => PathText.IsUnder(folder, path);
}
