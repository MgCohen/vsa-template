namespace Model.Slices.ExportModel;

using Facts.Infrastructure;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Umpire.Architecture;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;
using Umpire.Config;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;
using Data = Umpire.CheckModel;
using Finding = Operations.Domain.Shared.Finding;

sealed class ExportModelHandler(RunOptions options)
    : CommandHandler<ExportModelCommand, ExportModelResult> {
    public override Task<Result<ExportModelResult>> HandleAsync(IEnvelope<ExportModelCommand> envelope) =>
        Task.FromResult<Result<ExportModelResult>>(Export(envelope.Message));

    ExportModelResult Export(ExportModelCommand command) {
        var app = command.App;
        var block = app.Blocks.Current.Folder;
        var config = UmpireConfig.Find(block);
        var aliases = FolderAliasConfig.Of(config, block);
        var checkConfig = CheckConfig.Of(command.Mode == ReportMode.Error ? Data.CheckMode.Error : Data.CheckMode.Warn) with {
            Severities = StateModel.Severities(config.Values()),
        };
        var state = StateFiles.Of(block, command.State);
        if (state is not null) {
            DefinitionFile.Write(app.Definition, state.Folder);
        }
        var resolved = new ResolvedDefinition(app.Definition);
        var setup = Setup(options.References, checkConfig, aliases.BadKeys).ToList();
        return new ExportModelResult(setup, state?.Folder ?? "", app.Definition.GetType().FullName!) {
            Chains = TypeChains.Of(resolved),
        };
    }

    internal static IEnumerable<Finding> Setup(IReadOnlyList<string> references, CheckConfig checkConfig, IReadOnlyList<string> badAliases) {
        var found = references.Where(folder => !Directory.Exists(folder)).Select(folder => new Finding(
            RuleCodes.MissingReference, FindingSeverity.Warning,
            $"The reference folder {folder} does not exist, so the checks do not read its DLLs. "
            + "Make the folder, or remove it from umpire.check.references (--references)."))
            .Concat(badAliases.Select(key => new Finding(RuleCodes.BadFolderAlias, FindingSeverity.Warning,
                $"The folder alias {key} in {FolderAliasConfig.Key} is not a list of folders, so the checks do not use it. "
                + $"Write it as \"{key}\" = [\"\", \"App\"], with quotes on the key.")));
        foreach (var finding in found) {
            if (checkConfig.SeverityOf(finding.Code, Data.Severity.Warning) is { } severity) {
                yield return finding with { Severity = SeverityOf(severity) };
            }
        }
    }

    static FindingSeverity SeverityOf(Data.Severity severity) => severity switch {
        Data.Severity.Error => FindingSeverity.Error,
        Data.Severity.Warning => FindingSeverity.Warning,
        _ => FindingSeverity.Info,
    };
}
