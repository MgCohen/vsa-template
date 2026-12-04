namespace Model.Slices.ExportModel;

using Operations.Domain.Shared;
using IConceptChains = Umpire.CheckModel.IConceptChains;
using Snapshot = Umpire.CheckModel.Snapshot;

// Libraries: the facts of the External DLLs with no library file, read from the DLL and its PDB. CheckModel of the same job
// uses them (S4-7).
public sealed record ExportModelResult(IReadOnlyList<Finding> Findings, string State, string Architecture) : IOperationResult {
    public IReadOnlyList<Snapshot> Libraries { get; init; } = [];
    public IConceptChains? Chains { get; init; }
}