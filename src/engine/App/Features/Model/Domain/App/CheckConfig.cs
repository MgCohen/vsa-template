namespace Umpire.CheckModel;

public sealed record CheckConfig(
    CheckMode Mode,
    IReadOnlyDictionary<string, string> Severities,
    IReadOnlyList<FolderAlias> FolderAliases,
    IReadOnlyList<string> IgnoredFolders,
    IReadOnlyList<string> InnerBlocks,
    IReadOnlyList<FileMark> Inputs) {
    public static CheckConfig Of(CheckMode mode) => new(mode, new Dictionary<string, string>(), [], [], [], []);

    public Severity? SeverityOf(string code, Severity usual) {
        var severity = Configured(code, usual);
        return severity == Severity.Error && Mode == CheckMode.Warn ? Severity.Warning : severity;
    }

    Severity? Configured(string code, Severity usual) => !Severities.TryGetValue(code, out var text)
        ? usual
        : text.Trim().ToLowerInvariant() switch {
            "none" or "silent" => null,
            "error" => Severity.Error,
            "warning" => Severity.Warning,
            "suggestion" or "info" => Severity.Info,
            _ => usual,
        };
}
