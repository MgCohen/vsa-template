namespace UmpireEngine;

using Umpire.CheckModel;

sealed record RowParts(bool HasMembers, IReadOnlyList<RowUse> Uses);

sealed record RowUse(TypeName Target, FileFacts File);
