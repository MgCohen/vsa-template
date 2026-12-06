namespace Model.Slices.CheckCompilation;

using Operations.Domain.Shared;

public sealed record CheckCompilationResult(IReadOnlyList<Finding> Findings, bool InModel) : IOperationResult {
    public IReadOnlyList<FindingCode> Codes { get; init; } = [];
}
