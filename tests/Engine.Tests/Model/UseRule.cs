namespace CheckModel.Tests;

using Api = Umpire.Architecture;

sealed record UseRule(IReadOnlyList<RuleEntry> From, Api.Permission Permission, IReadOnlyList<RuleEntry> To);
