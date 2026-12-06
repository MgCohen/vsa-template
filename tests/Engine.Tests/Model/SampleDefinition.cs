namespace CheckModel.Tests;

using Umpire.CheckModel;
using Api = Umpire.Architecture;

sealed record SampleDefinition(
    string Name,
    IReadOnlyList<FolderAlias> FolderAliases,
    IReadOnlyList<PartDefinition> Parts,
    IReadOnlyList<UseRule> Uses,
    IReadOnlyList<TraitRule> Traits,
    string? Kernel = null);

sealed record PartDefinition(
    TypeName Concept,
    PartOptions Options,
    IReadOnlyList<TypeName> Types,
    IReadOnlyList<PartDefinition> Children,
    string? Folder = null,
    string? External = null);

sealed record PartOptions(
    Api.Permission DefaultPermission,
    Api.Boundary Boundary,
    Api.SameConcept SameConcept,
    Api.Depth Depth,
    Api.Access Access,
    Api.Presence Presence);

sealed record UseRule(IReadOnlyList<RuleEntry> From, Api.Permission Permission, IReadOnlyList<RuleEntry> To);

sealed record TraitRule(IReadOnlyList<RuleEntry> Subjects, Trait Condition);

sealed record RuleEntry(TypeName Concept);
