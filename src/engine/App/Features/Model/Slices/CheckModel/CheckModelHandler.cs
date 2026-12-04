namespace Model.Slices.CheckModel;

using Facts.Infrastructure;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Umpire.CheckModel;
using Umpire.Config;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;
using BlockFolders = Umpire.Architecture.BlockFolders;
using CheckMode = Umpire.CheckModel.CheckMode;
using ModelFinding = Umpire.CheckModel.Finding;

// The check reads only State/: the definition files and the facts. It makes the block settings from .umpireconfig at
// each run. First it deletes each facts file whose project file does not exist (the clean step).
sealed class CheckModelHandler(IFactSource<BlockFolderQuery, BlockFolders> folders, RunOptions options)
    : CommandHandler<CheckModelCommand, CheckModelResult> {
    public override Task<Result<CheckModelResult>> HandleAsync(IEnvelope<CheckModelCommand> envelope) =>
        Task.FromResult<Result<CheckModelResult>>(Check(envelope.Message));

    CheckModelResult Check(CheckModelCommand command) {
        CheckMode? given = command.Mode is { } mode ? mode == ReportMode.Error ? CheckMode.Error : CheckMode.Warn : null;
        var block = Path.GetFullPath(command.Block);
        Report report;
        try {
            if (StateFiles.Of(block, command.State, command.Chains) is not { } state) {
                // In the build job (Projects given), a used block with no .umpireconfig has no State/: it is not checked.
                report = new Report();
                if (command.Projects is null) {
                    report.Fail($"the block {block} has no State/ folder: add a .umpireconfig file, or give --state");
                }
            } else {
                state.Clean();
                report = StateCheck.Run(state, new StateInput(block) {
                    Mode = given ?? ConfiguredMode(block),
                    Projects = command.Projects,
                    InnerBlocks = command.InnerBlocks,
                    IgnoredFolders = options.IgnoredFolders.Count > 0 ? options.IgnoredFolders : null,
                    Definition = command.Definition,
                    Libraries = command.Libraries ?? [],
                    Bin = command.Bin,
                }, folders);
            }
        } catch (Exception e) when (e is not OperationCanceledException) {
            report = new Report();
            report.Fail($"{e.GetType().Name}: {e.Message}");
        }
        var effective = given ?? ConfiguredMode(block);
        var findings = report.Findings.Select(Converted).ToList();
        if (report.Reason is { } reason) {
            findings.Add(new Operations.Domain.Shared.Finding(DataCodes.NoModel,
                effective == CheckMode.Warn ? FindingSeverity.Warning : FindingSeverity.Error,
                $"The check did not run to its end: {reason}"));
        }
        return new CheckModelResult(findings, effective == CheckMode.Error ? ReportMode.Error : ReportMode.Warn);
    }

    static CheckMode ConfiguredMode(string block) {
        try {
            return CheckModes.Of(UmpireConfig.Find(block).Value(CheckModes.Key));
        } catch (Exception e) when (e is not OperationCanceledException) {
            return CheckModes.Default;
        }
    }

    internal static Operations.Domain.Shared.Finding Converted(ModelFinding finding) => new(
        finding.Code, SeverityOf(finding.Severity), finding.Text, finding.File, finding.File is null ? null : finding.Line,
        finding.File is null ? null : finding.Column);

    static FindingSeverity SeverityOf(Severity severity) => severity switch {
        Severity.Error => FindingSeverity.Error,
        Severity.Warning => FindingSeverity.Warning,
        _ => FindingSeverity.Info,
    };
}
