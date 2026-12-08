namespace Operations.Infrastructure;

using Operations.Domain.Shared;
using Umpire.Config;

public static class CheckMode {
    public static ReportMode Of(ReportMode? given, string folder) =>
        given ?? (Enum.TryParse<ReportMode>(Configured(folder), ignoreCase: true, out var mode) && Enum.IsDefined(typeof(ReportMode), mode)
            ? mode
            : ReportMode.Warn);

    static string? Configured(string folder) => CheckOptions.Of(UmpireConfig.Find(folder)).Mode;
}
