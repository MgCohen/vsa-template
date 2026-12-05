global using SampleModel;

namespace SampleModel;

using Umpire.CheckModel;

public sealed record SampleDefinition(
    string Name,
    IReadOnlyList<FolderAlias> FolderAliases,
    IReadOnlyList<PartDefinition> Parts,
    IReadOnlyList<UseRule> Uses,
    IReadOnlyList<CountRule> Counts,
    IReadOnlyList<MatchRule> Matches,
    IReadOnlyList<TraitRule> Traits,
    string? Kernel = null);
