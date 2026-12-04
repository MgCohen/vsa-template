namespace Model.Slices.CheckModel;

using Operations.Contracts.Commands;
using Operations.Domain.Shared;
using IConceptChains = Umpire.CheckModel.IConceptChains;

// Projects, InnerBlocks and Definition come from the earlier operations of the build job. With no value (a check
// with no compile), the check finds them in State/.
public sealed record CheckModelCommand(
    string Block, string State, ReportMode? Mode, IReadOnlyList<string>? Projects = null, IReadOnlyList<string>? InnerBlocks = null,
    string? Definition = null, IConceptChains? Chains = null, string? Bin = null)
    : JobOperation<CheckModelResult>, IOperationGroup {
    public static int Group => 8;
}