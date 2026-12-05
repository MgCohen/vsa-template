namespace Umpire.CheckModel;

public sealed record SubjectEntry(IReadOnlyList<Part> Parts, IReadOnlyList<TypeName> Types, IReadOnlyList<IPairFilter> PairFilters);
