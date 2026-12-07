namespace Facts.Domain.Shared;

using Umpire.IO;

public sealed record ReadOptions(
    IReadOnlyList<string> References, IReadOnlyList<string> IgnoredFolders) {
    public static ReadOptions None { get; } = new([], []);

    public IReadOnlyDictionary<string, ProjectSources> Projects { get; init; } =
        new Dictionary<string, ProjectSources>(StringComparer.OrdinalIgnoreCase);

    public static bool IsIgnored(string relative, IReadOnlyList<string> ignoredFolders) {
        var path = relative.Replace('\\', '/');
        return ignoredFolders.Any(folder =>
            path.StartsWith(PathText.Normal(folder) + "/", StringComparison.OrdinalIgnoreCase));
    }
}
