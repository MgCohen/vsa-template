namespace Changes.Domain.Shared;

using Operations.Domain.Shared;

public sealed record BlockStampResult(IReadOnlyList<Finding> Findings, bool Same, StampInputs? Inputs) : IOperationResult;
