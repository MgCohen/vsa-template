namespace Facts.Domain.Shared;

public sealed record SourceIndex(IReadOnlyDictionary<string, ProjectSources> Projects);
