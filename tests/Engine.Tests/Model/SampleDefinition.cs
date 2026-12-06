namespace CheckModel.Tests;

using Umpire.CheckModel;

sealed record SampleDefinition(
    string Name,
    IReadOnlyList<FolderAlias> FolderAliases,
    IReadOnlyList<PartDefinition> Parts,
    IReadOnlyList<UseRule> Uses,
    IReadOnlyList<TraitRule> Traits);
