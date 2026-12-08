namespace Umpire.CheckModel;

using Operations.Domain.Shared;

public sealed record CheckConfig(
    ReportMode Mode,
    IReadOnlyDictionary<string, string> Severities,
    IReadOnlyList<FolderAlias> FolderAliases,
    IReadOnlyList<string> IgnoredFolders,
    IReadOnlyList<string> InnerBlocks,
    IReadOnlyList<FileMark> Inputs) {
    public string Artifacts { get; internal init; } = Umpire.IO.IgnoredFolders.DefaultArtifacts;

    public static CheckConfig Of(ReportMode mode) => new(mode, new Dictionary<string, string>(), [], [], [], []);

    public FindingSeverity? SeverityOf(string code, FindingSeverity usual) =>
        Apply(new Finding(code, usual, ""))?.Severity;

    // The finding with the severity of umpire.<code>.severity, lowered by the mode Warn. Null: the code is off.
    public Finding? Apply(Finding finding) {
        if (Configured(finding.Code, finding.Severity) is not { } severity) {
            return null;
        }
        var set = finding with { Severity = severity };
        return Mode == ReportMode.Warn ? set.Lower(FindingSeverity.Warning, LoweredReason.Mode) : set;
    }

    FindingSeverity? Configured(string code, FindingSeverity usual) => !Severities.TryGetValue(code, out var text)
        ? usual
        : text.Trim().ToLowerInvariant() switch {
            "none" or "silent" => null,
            "error" => FindingSeverity.Error,
            "warning" => FindingSeverity.Warning,
            "suggestion" or "info" => FindingSeverity.Info,
            _ => usual,
        };
}
