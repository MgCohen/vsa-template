namespace Operations.Infrastructure;

using Operations.Domain.Shared;
using Umpire.Config;

public static class ReportModes {
    public const ReportMode Default = ReportMode.Warn;

    public static ReportMode? Parse(string? text) =>
        Enum.TryParse<ReportMode>(text, ignoreCase: true, out var mode) && Enum.IsDefined(typeof(ReportMode), mode)
            ? mode
            : null;

    public static ReportMode Of(string? text) => Parse(text) ?? Default;

    public static ReportMode Of(ReportMode? given, string folder) =>
        given ?? Of(CheckOptions.Of(UmpireConfig.Find(folder)).Mode);
}
