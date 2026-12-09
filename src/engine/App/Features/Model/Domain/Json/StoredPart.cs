namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record StoredPart(
    string Concept,
    string Id,
    IReadOnlyTagSet<Tag>? Tags = null,
    IReadOnlyList<string>? Types = null,
    IReadOnlyList<string>? Matches = null,
    string? Folder = null,
    string? Type = null,
    string? Assembly = null,
    StoredNamePattern? NamePattern = null,
    string? TakenBy = null);
