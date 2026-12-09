namespace Umpire.CheckModel;

public sealed record StoredFacts(
    int Version, FactsId Id, string? ProjectFile = null, IReadOnlyList<string>? NotCompiled = null,
    IReadOnlyList<string>? FilesWithNoType = null, IReadOnlyList<string>? References = null,
    IReadOnlyList<StoredType>? Types = null);
