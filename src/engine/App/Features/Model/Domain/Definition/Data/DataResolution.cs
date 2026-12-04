namespace Umpire.CheckModel;

public sealed record DataResolution(Definition Definition, IReadOnlyList<TypeName> NoFacts);
