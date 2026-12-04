namespace Model.Slices.ExportModel;

using Operations.Domain.Shared;
using IConceptChains = Umpire.CheckModel.IConceptChains;
using ProjectFacts = Umpire.CheckModel.ProjectFacts;

// Libraries: the facts of the External DLLs with no library file, read from the DLL and its PDB. CheckModel of the same job
// uses them (S4-7).
public sealed record ExportModelResult(IReadOnlyList<Finding> Findings, string State, string Definition) : IOperationResult {
    public IReadOnlyList<ProjectFacts> Libraries { get; init; } = [];
    public IConceptChains? Chains { get; init; }
}