namespace Model.Slices.SaveFacts;

using Operations.Domain.Shared;

public sealed record SaveFactsResult(IReadOnlyList<Finding> Findings) : IOperationResult;
