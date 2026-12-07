namespace Changes.Slices.FindBlockStamp;

using Operations.Domain.Shared;

public static class ChangesCodes {
    public static readonly string BlockSame = OperationCode.Of(FindBlockStampCommand.Group, 2);

    // The notice of a block that skips its check. The job gives it, because only the job knows if the block skips.
    public static Finding Skipped(string folder) => new(
        BlockSame, FindingSeverity.Info, $"The block {folder} did not change since its last check, so its check did not run.");
}
