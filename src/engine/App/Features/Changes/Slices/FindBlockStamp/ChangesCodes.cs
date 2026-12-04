namespace Changes.Slices.FindBlockStamp;

using Operations.Domain.Shared;

public static class ChangesCodes {
    public static readonly string BlockSame = OperationCode.Of<FindBlockStampCommand>(2);
}
