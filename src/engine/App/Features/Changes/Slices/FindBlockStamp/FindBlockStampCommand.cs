namespace Changes.Slices.FindBlockStamp;

using Changes.Domain.Shared;
using Facts.Domain.Shared;
using Operations.Contracts.Commands;

public sealed record FindBlockStampCommand(BlockEntry Block, BinIndex Bin, string Run) : JobOperation<BlockStampResult> {
    public const int Group = 2;
}
