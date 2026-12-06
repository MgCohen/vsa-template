namespace Umpire.CheckModel;

public sealed record Definition(
    int Format,
    string Name,
    IReadOnlyList<FolderAlias> FolderAliases,
    IReadOnlyList<PartDefinition> Parts,
    IReadOnlyList<UseRule> Uses,
    IReadOnlyList<CountRule> Counts,
    IReadOnlyList<MatchRule> Matches,
    IReadOnlyList<TraitRule> Traits,
    IReadOnlyList<PlaceRule> Places,
    IReadOnlyList<FileMark>? Sources = null,
    string? Kernel = null) {
    public const int CurrentFormat = 2;
}
