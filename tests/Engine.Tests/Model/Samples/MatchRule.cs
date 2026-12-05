namespace SampleModel;

using Umpire.CheckModel;

public sealed record MatchRule(
    IReadOnlyList<RuleEntry> Subjects, IReadOnlyList<int> Parts, TypeName Taken, IReadOnlyList<int> TakenParts,
    IReadOnlyList<int> GroupParts, TypeName? Group = null, bool IsReverse = false);
