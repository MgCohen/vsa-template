namespace CheckModel.Tests;

using Umpire.CheckModel;

sealed record PartDefinition(
    TypeName Concept,
    PartOptions Options,
    IReadOnlyList<TypeName> Types,
    IReadOnlyList<PartDefinition> Children,
    string? Folder = null,
    string? External = null);
