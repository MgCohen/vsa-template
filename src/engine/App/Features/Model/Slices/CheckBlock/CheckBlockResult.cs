namespace Model.Slices.CheckBlock;

using Operations.Domain.Shared;

public sealed record CheckBlockResult(IReadOnlyList<Finding> Findings, ReportMode Mode) : IOperationResult;
