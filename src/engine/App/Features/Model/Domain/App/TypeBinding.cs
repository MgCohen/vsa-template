namespace Umpire.CheckModel;

public sealed record TypeBinding(Part Part, TypeName Type, IReadOnlyList<string> Paths);
