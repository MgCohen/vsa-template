namespace CheckModel.Tests;

using Umpire.Architecture;

sealed record TraitRule(IReadOnlyList<RuleEntry> Subjects, TraitTerm Trait);
