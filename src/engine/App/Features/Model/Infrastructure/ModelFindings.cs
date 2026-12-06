namespace Model.Infrastructure;

using Operations.Domain.Shared;
using Umpire.CheckModel;
using ModelFinding = Umpire.CheckModel.Finding;

public static class ModelFindings {
    public static Operations.Domain.Shared.Finding Converted(ModelFinding finding) => new(
        finding.Code,
        SeverityOf(finding.Severity),
        finding.Text,
        finding.File,
        finding.File is null ? null : finding.Line,
        finding.File is null ? null : finding.Column);

    static FindingSeverity SeverityOf(Severity severity) => severity switch {
        Severity.Error => FindingSeverity.Error,
        Severity.Warning => FindingSeverity.Warning,
        _ => FindingSeverity.Info,
    };
}
