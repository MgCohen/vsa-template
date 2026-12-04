namespace Model.Slices.CheckModel;

using Operations.Contracts.Commands;
using Operations.Domain.Shared;
using IConceptChains = Umpire.CheckModel.IConceptChains;
using Snapshot = Umpire.CheckModel.Snapshot;

// Projects, InnerBlocks, Architecture and Libraries come from the earlier operations of the build job. With no value (a check
// with no compile), the check finds them in State/.
public sealed record CheckModelCommand(
    string Block, string State, ReportMode? Mode, IReadOnlyList<string>? Projects = null, IReadOnlyList<string>? InnerBlocks = null,
    string? Architecture = null, IReadOnlyList<Snapshot>? Libraries = null, IConceptChains? Chains = null)
    : JobOperation<CheckModelResult>, IOperationGroup {
    public static int Group => 8;
}