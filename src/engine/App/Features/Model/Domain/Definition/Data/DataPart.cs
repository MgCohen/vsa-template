namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record DataPart(
    int Concept,
    string Id,
    IReadOnlyTagSet<DataTag> Tags,
    IReadOnlyList<int> Types,
    IReadOnlyList<MatchVerb> Matches,
    string? Folder = null,
    string? Type = null,
    string? Assembly = null,
    NamePattern? NamePattern = null,
    int? TakenBy = null) {
    public const string External = "external";
    public const char Separator = ':';
}
