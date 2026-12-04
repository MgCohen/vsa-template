namespace Jobs.Slices.BuildJob;

using Blocks.Domain.Shared;
using Blocks.Slices.FindBlocks;
using Changes.Slices.FindChanges;
using Changes.Slices.WriteBlockStamp;
using Changes.Slices.WriteStamp;
using LoadApp.Domain.Shared;
using LoadApp.Slices.LoadApp;
using Model.Slices.CheckModel;
using Model.Slices.ExportModel;
using Operations.Infrastructure;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;
using Versions.Slices.CheckVersions;

sealed class BuildJobHandler(IBus bus, OperationLog log, RunOptions options)
    : RequestHandler<BuildJobRequest, BuildJobReport> {
    public override async Task<Result<BuildJobReport>> HandleAsync(IEnvelope<BuildJobRequest> envelope) {
        var given = envelope.Message;
        var job = given with { Mode = CheckMode.Of(given.Mode, given.Folder) };
        options.FailFast = job.FailFast;
        options.Apply(
            CheckSettings.Of(job.Folder, job.References, job.SourceRoot, job.IgnoredFolders, job.ProjectChecks));
        options.Use(job.State, job.Bin);
        await Check(job, envelope.Cancellation);
        return new BuildJobReport(job.Mode!.Value, [.. log.Findings]);
    }

    async Task Check(BuildJobRequest job, CancellationToken ct) {
        var changes = await bus.Publish(new FindChangesCommand(job.Folder, job.Bin, Inputs(job)), ct);
        if (changes.IsSuccess && changes.Value.Same) {
            return;
        }
        var before = log.Findings.Count;
        var used = await Block(job, new FindBlocksCommand(job.Project.Length > 0 ? job.Project : job.Folder, job.Bin, job.Block), ct);
        foreach (var folder in used) {
            await Block(job, new FindBlocksCommand(folder, job.Bin, "", IsUsed: true), ct);
        }
        if (changes.IsSuccess && log.OnlyInfoSince(before)) {
            await bus.Publish(new WriteStampCommand(job.Bin, changes.Value.Hash), ct);
        }
    }

    async Task<IReadOnlyList<string>> Block(BuildJobRequest job, FindBlocksCommand find, CancellationToken ct) {
        var blocks = await bus.Publish(find, ct);
        if (!blocks.IsSuccess) {
            return [];
        }
        var tree = blocks.Value.Blocks;
        var findStamp = new FindBlockStampCommand(tree.Current, blocks.Value.Bin, Inputs(job));
        var stamp = await bus.Publish(findStamp, ct);
        if (stamp.IsSuccess) {
            log.Add(stamp.Value.Findings);
        }
        if (stamp.IsSuccess && stamp.Value.Same) {
            return tree.Used;
        }
        var before = log.Findings.Count;
        await Check(job, find, blocks.Value, ct);
        if (stamp.IsSuccess && log.OnlyInfoSince(before)) {
            await bus.Publish(new WriteBlockStampCommand(stamp.Value.File, stamp.Value.Hash), ct);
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
            ? await bus.Publish(new ExportModelCommand(app.Value, found.Bin, state, job.Mode!.Value), ct)
            : log.Skip<ExportModelCommand, ExportModelResult>();
        if (export.IsSuccess) {
            await bus.Publish(new CheckModelCommand(
                tree.Current.Folder, export.Value.State, job.Mode, app.Value.Projects, tree.InnerFolders, export.Value.Architecture,
                export.Value.Libraries, export.Value.Chains), ct);
        } else {
            log.Skip<CheckModelCommand, CheckModelResult>();
        }
    }

    string Inputs(BuildJobRequest job) => options.Inputs(job.Mode, job.Skip, job.Block);
}
