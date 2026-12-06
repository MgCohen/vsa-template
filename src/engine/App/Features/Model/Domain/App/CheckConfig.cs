namespace Umpire.CheckModel;

using Operations.Domain.Shared;

public sealed record CheckConfig(
    CheckMode Mode,
    IReadOnlyDictionary<string, string> Severities,
    IReadOnlyList<FolderAlias> FolderAliases,
    IReadOnlyList<string> IgnoredFolders,
    IReadOnlyList<string> InnerBlocks,
    IReadOnlyList<FileMark> Inputs) {
    public static CheckConfig Of(CheckMode mode) => new(mode, new Dictionary<string, string>(), [], [], [], []);

    public FindingSeverity? SeverityOf(string code, FindingSeverity usual) {
        var severity = Configured(code, usual);
        return severity == FindingSeverity.Error && Mode == CheckMode.Warn ? FindingSeverity.Warning : severity;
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
