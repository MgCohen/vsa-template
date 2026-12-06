namespace Operations.Domain.Shared;

// From: the severity of the code before the change. Reason: LoweredReason.Mode or LoweredReason.OldFacts.
public sealed record Lowered(FindingSeverity From, string Reason);
