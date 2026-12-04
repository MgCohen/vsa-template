namespace Model.Slices.ExportModel;

using Operations.Domain.Shared;
using IConceptChains = Umpire.CheckModel.IConceptChains;

public sealed record ExportModelResult(IReadOnlyList<Finding> Findings, string State, string Definition) : IOperationResult {
    public IConceptChains? Chains { get; init; }
}