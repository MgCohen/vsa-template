namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record StoredType(
    string Ref, bool? Local = null, IReadOnlyList<string>? Paths = null, IReadOnlyTagSet<TypeTag>? Tags = null,
    IReadOnlyList<string>? Relations = null);
