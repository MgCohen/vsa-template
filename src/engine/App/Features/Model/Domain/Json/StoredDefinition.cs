namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record StoredDefinition(
    int Version,
    string Name,
    string? Kernel = null,
    IReadOnlyTagSet<Tag>? Tags = null,
    IReadOnlyList<string>? Types = null,
    IReadOnlyList<FolderAlias>? FolderAliases = null,
    IReadOnlyList<StoredPart>? Parts = null,
    IReadOnlyList<StoredRule>? Rules = null);
