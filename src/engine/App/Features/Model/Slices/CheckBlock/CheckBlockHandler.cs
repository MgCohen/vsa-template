namespace Model.Slices.CheckBlock;

using Facts.Infrastructure;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Umpire.CheckModel;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

// The check reads only State/: the definition files and the facts. It makes the block settings from .umpireconfig at
// each run. First it deletes each facts file whose project file does not exist (the clean step).
sealed class CheckBlockHandler(IEnumerable<ArchCheck> checks, RunOptions options)
    : CommandHandler<CheckBlockCommand, CheckBlockResult> {
    public override Task<Result<CheckBlockResult>> HandleAsync(IEnvelope<CheckBlockCommand> envelope) =>
        Task.FromResult<Result<CheckBlockResult>>(Check(envelope.Message));

    CheckBlockResult Check(CheckBlockCommand command) {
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
                    Mode = ReportModes.Of(command.Mode, block),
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
        var mode = ReportModes.Of(command.Mode, block);
        var findings = report.Findings.Select(f => f with { Block = block }).ToList();
        if (report.Reason is { } reason) {
            findings.Add(new Finding(DataCodes.NoModel,
                mode == ReportMode.Warn ? FindingSeverity.Warning : FindingSeverity.Error,
                $"The check did not run to its end: {reason}") {
                Kind = FindingKind.Data,
                Block = block,
            });
        }
        return new CheckBlockResult(findings, mode);
    }

}
