namespace Jobs.Slices.BuildJob;

using Blocks.Domain.Shared;
using Blocks.Slices.FindBlocks;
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

sealed class BuildJobHandler(IBus bus, OperationLog log, RunOptions options)
    : RequestHandler<BuildJobRequest, BuildJobReport> {
    FindingsCache cache = null!;

    public override async Task<Result<BuildJobReport>> HandleAsync(IEnvelope<BuildJobRequest> envelope) {
        var given = envelope.Message;
        BuildJobRequest job;
        CheckSettings settings;
        try {
            job = given with { Mode = ReportModes.Of(given.Mode, given.Folder) };
            settings = CheckSettings.Of(
                job.Folder, job.References, job.IgnoredFolders, job.ProjectChecks, job.Definitions);
        } catch (Exception e) when (RunCodes.IsConfigError(e) && !given.FailFast) {
            return new BuildJobReport(ReportMode.Error, [RunCodes.ConfigError(e)]);
        }
        options.FailFast = job.FailFast;
        options.Use(settings, job.State);
        cache = FindingsCache.Of(log, job.Findings, job.Bin, job.Folder);
        await Check(job, envelope.Cancellation);
        log.Add(WarnModeNote(job.Mode!.Value));
        return cache.Save(new BuildJobReport(job.Mode!.Value, [.. log.Findings]));
    }

    static IReadOnlyList<Finding> WarnModeNote(ReportMode mode) => mode == ReportMode.Warn
        ? [new Finding(RunCodes.WarnMode, FindingSeverity.Info,
            "The mode is Warn, so each finding of this run is a warning. Set umpire.check.mode = \"Error\".")]
        : [];

    async Task Check(BuildJobRequest job, CancellationToken ct) {
        var project = job.Project.Length > 0 ? job.Project : job.Folder;
        var used = await Block(job, new FindBlocksCommand(project, job.Bin, job.Block, LibraryRoot: job.LibraryRoot), ct);
        foreach (var folder in used) {
            await Block(job, new FindBlocksCommand(folder, job.Bin, "", IsUsed: true), ct);
        }
    }

    async Task<IReadOnlyList<string>> Block(BuildJobRequest job, FindBlocksCommand find, CancellationToken ct) {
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

    async Task Check(BuildJobRequest job, FindBlocksCommand find, FindBlocksResult found, CancellationToken ct) {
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
