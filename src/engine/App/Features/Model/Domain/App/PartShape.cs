namespace Umpire.CheckModel;

public sealed record PartShape(
    TypeName Concept,
    bool IsGroup,
    bool IsBlockPlace,
    bool IsKernelRoot,
    bool IsBlock,
    bool IsApp,
    PartOptions Options,
    IReadOnlyList<TypeName> Types,
    string? Folder = null,
    string? External = null,
    NameRule? Name = null,
    TypeName? TakenBy = null);
