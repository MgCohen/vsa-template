namespace SampleModel;

using Umpire.CheckModel;

public sealed record TraitRule(IReadOnlyList<RuleEntry> Subjects, IReadOnlyList<int> Parts, Trait Condition);
