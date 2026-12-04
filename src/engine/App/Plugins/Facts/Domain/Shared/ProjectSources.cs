namespace Facts.Domain.Shared;

public sealed record ProjectSources(IReadOnlyList<string> Files, IReadOnlyList<TypeSource> Types) {
    public string? ProjectFile { get; init; }
}
