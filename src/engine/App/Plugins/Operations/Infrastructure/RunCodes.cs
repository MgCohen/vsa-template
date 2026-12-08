namespace Operations.Infrastructure;

using Operations.Domain.Shared;

public static class RunCodes {
    public static readonly string CouldNotRun = OperationCode.Run(1);
    public static readonly string Skipped = OperationCode.Run(2);
    public static readonly string CheckOff = OperationCode.Run(5);
    public static readonly string WarnMode = OperationCode.Run(6);

    public static bool IsConfigError(Exception e) => e is FormatException or InvalidOperationException;

    public static Finding ConfigError(Exception e) =>
        new(CouldNotRun, FindingSeverity.Error, $"The check could not read its .umpireconfig file: {e.Message}");
}
