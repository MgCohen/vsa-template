namespace Umpire.CheckModel;

public sealed record MergedType(TypeName Name, TypeName? Base, IReadOnlyList<TypeName> Bases, MergedData Data, string Source);
