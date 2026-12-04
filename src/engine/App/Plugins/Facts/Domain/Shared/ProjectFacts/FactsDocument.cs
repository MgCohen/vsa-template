namespace Umpire.CheckModel;

public sealed record FactsDocument(
    int Version, IReadOnlyList<string>? NotCompiled = null, IReadOnlyList<string>? FilesWithNoType = null, IReadOnlyList<FactsEntry>? Types = null);
