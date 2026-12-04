namespace Umpire.CheckModel;

public sealed record DataPart(
    int Concept,
    string Path,
    IReadOnlyList<IPartTag> Tags,
    IReadOnlyList<IModifier> Modifiers,
    IReadOnlyList<int> Types,
    IReadOnlyList<MatchVerb> Matches,
    string? Folder = null,
    string? Type = null,
    string? Assembly = null,
    NamePattern? NamePattern = null,
    int? TakenBy = null) {
    public const string External = "external";
    public const char Separator = ':';

    public bool Has(string tag) => Tags.Any(t => t.Type == tag);
}
