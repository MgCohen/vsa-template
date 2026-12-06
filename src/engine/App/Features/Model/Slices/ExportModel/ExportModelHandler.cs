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
    // The keys of the fix data: the missing reference folder (UMP020205) and the bad alias key (UMP020206).
    public const string FolderKey = "folder";
    public const string KeyKey = "key";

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
            DefinitionFile.Write(app.Definition, state.Layout);
        }
        var setup = Setup(options.References, checkConfig, aliases.BadKeys).Select(f => f with { Block = block }).ToList();
        return new ExportModelResult(setup, state?.Folder ?? "", app.Definition.GetType().FullName!);
    }

    internal static IEnumerable<Finding> Setup(IReadOnlyList<string> references, CheckConfig checkConfig, IReadOnlyList<string> badAliases) {
        var found = references.Where(folder => !Directory.Exists(folder)).Select(folder => new Finding(
            RuleCodes.MissingReference, FindingSeverity.Warning,
            $"The reference folder {folder} does not exist, so the checks do not read its DLLs. "
            + "Make the folder, or remove it from umpire.check.references (--references).") {
                Data = new Dictionary<string, string> { [FolderKey] = folder },
            })
            .Concat(badAliases.Select(key => new Finding(RuleCodes.BadFolderAlias, FindingSeverity.Warning,
                $"The folder alias {key} in {FolderAliasConfig.Key} is not a list of folders, so the checks do not use it. "
                + $"Write it as \"{key}\" = [\"\", \"App\"], with quotes on the key.") {
                Data = new Dictionary<string, string> { [KeyKey] = key },
            }));
        foreach (var finding in found) {
            if (checkConfig.Apply(finding with { Kind = FindingKind.Data }) is { } applied) {
                yield return applied;
            }
        }
    }
}
