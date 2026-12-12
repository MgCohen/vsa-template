namespace Facts.Domain.Shared;

public sealed record ReadOptions(
    IReadOnlyList<string> References, IReadOnlyList<string> IgnoredFolders) {
    public static ReadOptions None { get; } = new([], []);

    public IReadOnlyDictionary<string, ProjectSources> Projects { get; init; } =
        new Dictionary<string, ProjectSources>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<string> Definitions { get; init; } = [];
}
