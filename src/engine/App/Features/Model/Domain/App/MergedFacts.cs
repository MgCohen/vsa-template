namespace Umpire.CheckModel;

public sealed record MergedFacts(IReadOnlyList<MergedType> Types, IReadOnlyList<BaseConflict> Conflicts);
