namespace Umpire.Architecture;

using System.Collections.Generic;

public sealed record ArchType(TypeRef Ref, IReadOnlyTagSet<TypeTag> Tags, IReadOnlyList<Relation> Relations);
