namespace Operations.Infrastructure;

using Operations.Domain.Shared;

public static class RunCodes {
    public static readonly string CouldNotRun = OperationCode.Run(1);
    public static readonly string Skipped = OperationCode.Run(2);
    public static readonly string WarnMode = OperationCode.Run(6);
}
