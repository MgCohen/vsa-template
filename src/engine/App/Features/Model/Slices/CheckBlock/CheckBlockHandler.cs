namespace Model.Slices.CheckBlock;

using Facts.Infrastructure;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Umpire.CheckModel;
using Umpire.Config;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;
using CheckMode = Umpire.CheckModel.CheckMode;

// The check reads only State/: the definition files and the facts. It makes the block settings from .umpireconfig at
// each run. First it deletes each facts file whose project file does not exist (the clean step).
sealed class CheckBlockHandler(IEnumerable<ArchCheck> checks, RunOptions options)
    : CommandHandler<CheckBlockCommand, CheckBlockResult> {
    public override Task<Result<CheckBlockResult>> HandleAsync(IEnvelope<CheckBlockCommand> envelope) =>
        Task.FromResult<Result<CheckBlockResult>>(Check(envelope.Message));

    CheckBlockResult Check(CheckBlockCommand command) {
        CheckMode? given = command.Mode is { } mode ? mode == ReportMode.Error ? CheckMode.Error : CheckMode.Warn : null;
        var block = Path.GetFullPath(command.Block);
        Report report;
        try {
            if (StateFiles.Of(block, command.State) is not { } state) {
                // In the build job (Projects given), a used block with no .umpireconfig has no State/: it is not checked.
                report = new Report();
                if (command.Projects is null) {
                    report.Fail($"the block {block} has no State/ folder: add a .umpireconfig file, or give --state");
                } else {
                    report.Add(StateCheck.NotChecked(block, "it has no State/ folder. Add a .umpireconfig file"));
                }
            } else {
                state.Clean();
                report = StateCheck.Run(state, new StateInput(block) {
                    Mode = given ?? ConfiguredMode(block),
                    Projects = command.Projects,
                    InnerBlocks = command.InnerBlocks,
                    IgnoredFolders = options.IgnoredFolders.Count > 0 ? options.IgnoredFolders : null,
                    Definition = command.Definition,
                    Bin = command.Bin,
                    Definitions = command.Bin is { } bin ? DefinitionDlls.Of(bin, options.Definitions) : [],
                }, checks);
            }
        } catch (Exception e) when (e is not OperationCanceledException) {
            report = new Report();
            report.Fail($"{e.GetType().Name}: {e.Message}");
        }
        var effective = given ?? ConfiguredMode(block);
        var findings = report.Findings.Select(f => f with { Block = block }).ToList();
        if (report.Reason is { } reason) {
            findings.Add(new Finding(DataCodes.NoModel,
                effective == CheckMode.Warn ? FindingSeverity.Warning : FindingSeverity.Error,
                $"The check did not run to its end: {reason}") {
                Kind = FindingKind.Data,
                Block = block,
            });
        }
        return new CheckBlockResult(findings, effective == CheckMode.Error ? ReportMode.Error : ReportMode.Warn);
    }

    static CheckMode ConfiguredMode(string block) {
        try {
            return CheckModes.Of(CheckOptions.Of(UmpireConfig.Find(block)).Mode);
        } catch (Exception e) when (e is not OperationCanceledException) {
            return CheckModes.Default;
        }
    }
}
