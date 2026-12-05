namespace Umpire.CheckModel;

public sealed record DataResolution(
    Definition Definition, IReadOnlyList<TypeName> NoFacts, IReadOnlyDictionary<string, IReadOnlyList<string>> Bases);
