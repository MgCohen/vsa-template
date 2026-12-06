namespace Model.Slices.CheckCompilation;

using Facts.Domain.Shared.Compile;
using Model.Infrastructure;
using Operations.Domain.Shared;
using Umpire.CheckModel;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;
using ModelFinding = Umpire.CheckModel.Finding;

sealed class CheckCompilationHandler(ModelRuns runs, IEnumerable<ArchCheck> checks)
    : CommandHandler<CheckCompilationCommand, CheckCompilationResult> {
    const string DataTitle = "The data of the check model";

    static readonly IReadOnlyList<string> dataIds = [
        DataCodes.NoModel, DataCodes.NoFacts, DataCodes.OldFacts, DataCodes.NotSaved, DataCodes.SameAssembly, DataCodes.NotInScope,
    ];

    IReadOnlyList<FindingCode> Codes => [
        .. checks.SelectMany(check => check.Codes).Where(code => !dataIds.Contains(code.Id))
            .Select(code => new FindingCode(code.Id, code.Title, AtEnd: false)),
        .. dataIds.Select(id => new FindingCode(id, DataTitle, AtEnd: true)),
    ];

    public override Task<Result<CheckCompilationResult>> HandleAsync(IEnvelope<CheckCompilationCommand> envelope) {
        var command = envelope.Message;
        if (command.Stage == CompileStage.Load) {
            return Task.FromResult<Result<CheckCompilationResult>>(new CheckCompilationResult([], false) { Codes = Codes });
        }
        var run = runs.Of(command.Project);
        var findings = command.Stage switch {
            CompileStage.Type when command.Type is { } type => run.Check(new TypeName(type.FullName, type.Assembly)),
            CompileStage.End => run.End(command.HasErrors),
            _ => [],
        };
        return Task.FromResult<Result<CheckCompilationResult>>(new CheckCompilationResult([.. findings.Select(Converted)], run.IsLoaded));
    }

    static Operations.Domain.Shared.Finding Converted(ModelFinding finding) => new(
        finding.Code, SeverityOf(finding.Severity), finding.Text, finding.File, finding.File is null ? null : finding.Line,
        finding.File is null ? null : finding.Column);

    static FindingSeverity SeverityOf(Severity severity) => severity switch {
        Severity.Error => FindingSeverity.Error,
        Severity.Warning => FindingSeverity.Warning,
        _ => FindingSeverity.Info,
    };
}
