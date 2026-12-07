namespace Changes.Slices.FindBlockStamp;

using Changes.Domain.Shared;
using Facts.Domain.Shared;
using Operations.Contracts.Commands;
using Operations.Domain.Shared;

public sealed record FindBlockStampCommand(BlockEntry Block, BinIndex Bin, string Run) : JobOperation<BlockStampResult> {
    public const int Group = 2;

    public static readonly string BlockSame = OperationCode.Of(Group, 2);

    // The notice of a block that skips its check. The job gives it, because only the job knows if the block skips.
    public static Finding Skipped(string folder) => new(
        BlockSame, FindingSeverity.Info, $"The block {folder} did not change since its last check, so its check did not run.");
}
