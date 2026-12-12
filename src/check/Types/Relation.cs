namespace Umpire.Architecture;

using System.Collections.Generic;

public sealed record Relation(
    RelationKind Kind, TypeRef Target, IReadOnlyList<TypeRef> Args, Access? Access = null, string? Member = null);
