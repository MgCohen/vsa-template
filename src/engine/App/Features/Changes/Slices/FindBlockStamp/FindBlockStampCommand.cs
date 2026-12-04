namespace Changes.Slices.FindBlockStamp;

using Changes.Domain.Shared;
using Facts.Domain.Shared;
using Operations.Contracts.Commands;
using Operations.Domain.Shared;

public sealed record FindBlockStampCommand(BlockEntry Block) : JobOperation<BlockStampResult>, IOperationGroup {
    public static int Group => 2;
}
