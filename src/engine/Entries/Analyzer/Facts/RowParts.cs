namespace UmpireEngine;

using Umpire.CheckModel;

sealed record RowParts(bool HasMembers, IReadOnlyList<TypeName> Uses);
