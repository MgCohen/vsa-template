namespace Jobs.Slices.CheckJob;

using Blocks.Domain.Shared;
using Blocks.Slices.FindBlocks;
using Build.Slices.BuildApp;
using Changes.Slices.FindBlockStamp;
using Changes.Slices.WriteBlockStamp;
using Jobs.Infrastructure;
using LoadApp.Domain.Shared;
using LoadApp.Slices.LoadApp;
using Model.Slices.CheckBlock;
using Model.Slices.ExportModel;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;
using Versions.Slices.CheckVersions;

sealed class CheckJobHandler(IBus bus, OperationLog log, RunOptions options)
    : RequestHandler<CheckJobRequest, CheckJobReport> {
    FindingsCache cache = null!;

    public override async Task<Result<CheckJobReport>> HandleAsync(IEnvelope<CheckJobRequest> envelope) {
        try {
            return await Run(envelope.Message, envelope.Cancellation);
        } catch (Exception e) when (RunCodes.IsConfigError(e)) {
            return new CheckJobReport(ReportMode.Error, [RunCodes.ConfigError(e)]);
        }
    }

    async Task<CheckJobReport> Run(CheckJobRequest given, CancellationToken ct) {
        if (given.Model) {
            options.Apply(CheckSettings.Of(
                given.Folder, given.References, given.IgnoredFolders, given.ProjectChecks, given.Definitions));
            options.Use(given.State, given.Bin);
            var model = await bus.Publish(new CheckBlockCommand(given.Folder, options.State ?? "", given.Mode), ct);
            var mode = model.IsSuccess ? model.Value.Mode : CheckMode.Of(given.Mode, given.Folder);
            var onlyExplicitFindingsFile = FindingsCache.Of(log, given.Findings, "", given.Folder);
            return onlyExplicitFindingsFile.Save(new CheckJobReport(mode, [.. log.Findings]));
        }
        var job = given with { Mode = CheckMode.Of(given.Mode, given.Folder) };
        options.FailFast = job.FailFast;
        options.Apply(
            CheckSettings.Of(job.Folder, job.References, job.IgnoredFolders, job.ProjectChecks, job.Definitions));
        options.Use(job.State, job.Bin);
        cache = FindingsCache.Of(log, job.Findings, job.Bin, job.Folder);
        var build = await bus.Publish(new BuildAppCommand(job.Project, job.Bin), ct);
        if (build.IsSuccess && !build.Value.Failed) {
            await Check(job, ct);
        } else {
            log.Skip<FindBlocksCommand, FindBlocksResult>();
        }
        log.Add(WarnModeNote(job.Mode!.Value));
        return cache.Save(new CheckJobReport(job.Mode!.Value, [.. log.Findings]));
    }

    static IReadOnlyList<Finding> WarnModeNote(ReportMode mode) => mode == ReportMode.Warn
        ? [new Finding(RunCodes.WarnMode, FindingSeverity.Info,
            "The mode is Warn, so each finding of this run is a warning. Set umpire.check.mode = \"Error\".")]
        : [];

    async Task Check(CheckJobRequest job, CancellationToken ct) {
        var project = job.Project.Length > 0 ? job.Project : job.Folder;
        var used = await Block(job, new FindBlocksCommand(project, job.Bin, job.Block, LibraryRoot: job.LibraryRoot), ct);
        foreach (var folder in used) {
            await Block(job, new FindBlocksCommand(folder, job.Bin, "", IsUsed: true), ct);
        }
    }

    async Task<IReadOnlyList<string>> Block(CheckJobRequest job, FindBlocksCommand find, CancellationToken ct) {
        var blocks = await bus.Publish(find, ct);
        if (!blocks.IsSuccess) {
            return [];
        }
        var tree = blocks.Value.Blocks;
        var run = $"used={find.IsUsed}|skip={job.Skip}|findings={cache.Run}";
        var stamp = await bus.Publish(new FindBlockStampCommand(tree.Current, blocks.Value.Bin, run), ct);
        var inputs = stamp.IsSuccess ? stamp.Value.Inputs : null;
        if (stamp.IsSuccess && stamp.Value.Same && cache.Replay(tree.Current.Folder, inputs!.Value())) {
            return tree.Used;
        }
        var before = log.Findings.Count;
        await Check(job, find, blocks.Value, ct);
        log.SetBlockSince(before, tree.Current.Folder);
        if (inputs is not null && cache.CanStamp(tree.Current.Folder, before)) {
            var written = await bus.Publish(new WriteBlockStampCommand(tree.Current, inputs), ct);
            if (written.IsSuccess) {
                cache.Stamped(tree.Current.Folder, written.Value.Value);
            }
        }
        return tree.Used;
    }

    async Task Check(CheckJobRequest job, FindBlocksCommand find, FindBlocksResult found, CancellationToken ct) {
        var tree = found.Blocks;
        var versions = await bus.Publish(new CheckVersionsCommand(tree.Current.Folder, job.Bin), ct);
        var app = versions.IsSuccess
            ? await bus.Publish(new LoadAppCommand(tree, found.Bin, job.Skip, find.IsUsed), ct)
            : log.Skip<LoadAppCommand, AppInput>();
        var state = options.StateOf(tree.Current.Folder);
        var export = app.IsSuccess
            ? await bus.Publish(new ExportModelCommand(app.Value, state, job.Mode!.Value), ct)
            : log.Skip<ExportModelCommand, ExportModelResult>();
        if (export.IsSuccess) {
            var projects = found.ProjectsToCheck(find.IsUsed, app.Value.Projects);
            await bus.Publish(new CheckBlockCommand(
                tree.Current.Folder, export.Value.State, job.Mode, projects, tree.InnerFolders, export.Value.Definition,
                Bin: job.Bin), ct);
        } else {
            log.Skip<CheckBlockCommand, CheckBlockResult>();
        }
    }
}
