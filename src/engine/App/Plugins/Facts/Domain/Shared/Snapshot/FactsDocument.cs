namespace Umpire.CheckModel;

public sealed record FactsDocument(
    int Version, string Project, string? Root = null, string? Block = null, string? ProjectFile = null, string? Target = null,
    IReadOnlyList<string>? NotCompiled = null, IReadOnlyList<string>? FilesWithNoType = null, IReadOnlyList<FactsEntry>? Types = null);
