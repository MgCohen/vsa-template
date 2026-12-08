namespace Operations.Infrastructure;

using Operations.Domain.Shared;
using Umpire.Config;

public static class CheckMode {
    public static ReportMode Of(ReportMode? given, string folder) =>
        given ?? (Enum.TryParse<ReportMode>(Configured(folder), ignoreCase: true, out var mode) && Enum.IsDefined(typeof(ReportMode), mode)
            ? mode
            : ReportMode.Warn);

    static string? Configured(string folder) {
        try {
            return CheckOptions.Of(UmpireConfig.Find(folder)).Mode;
        } catch (Exception e) when (e is not OperationCanceledException) {
            return null;
        }
    }
}
