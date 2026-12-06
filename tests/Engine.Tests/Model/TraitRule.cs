namespace CheckModel.Tests;

using Umpire.CheckModel;

sealed record TraitRule(IReadOnlyList<RuleEntry> Subjects, Trait Condition);
