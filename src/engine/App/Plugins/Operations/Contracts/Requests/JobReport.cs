namespace Operations.Contracts.Requests;

using Operations.Domain.Shared;
using Umpire.Vsa.Contracts.Requests;

public abstract record JobReport(ReportMode Mode, IReadOnlyList<Finding> Findings) : IResponse {
    const string Umpire = "UMP";
    static readonly string BuildFailed = OperationCode.Prefix + "01";

    // The findings as each output shows them: no duplicates, lowered by the mode Warn, in a fixed order.
    public IReadOnlyList<Finding> Reported => Of(Mode, Findings);

    public static IReadOnlyList<Finding> Of(ReportMode mode, IReadOnlyList<Finding> findings) => [
        .. findings.Distinct()
            .Select(f => mode == ReportMode.Warn && !IsOfBuild(f) ? f.Lower(FindingSeverity.Warning, LoweredReason.Mode) : f)
            .OrderBy(f => f.File is not null)
            .ThenBy(f => f.File, StringComparer.Ordinal)
            .ThenBy(f => f.Line ?? 0)
            .ThenBy(f => f.Column ?? 0)
            .ThenBy(f => f.Code, StringComparer.Ordinal)
            .ThenBy(f => f.Message, StringComparer.Ordinal),
    ];

    // A finding of the compiler or of a failed build keeps its severity in the mode Warn.
    static bool IsOfBuild(Finding finding) =>
        !finding.Code.StartsWith(Umpire, StringComparison.Ordinal) || finding.Code.StartsWith(BuildFailed, StringComparison.Ordinal);
}
