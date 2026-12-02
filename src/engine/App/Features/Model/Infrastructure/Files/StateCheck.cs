namespace Umpire.CheckModel;

using Facts.Infrastructure;
using BlockFolders = Umpire.Architecture.BlockFolders;

public static class StateCheck {
    public static Report Run(StateFolder state, CheckMode? mode = null) => Run(state, new BlockFolderSource(), mode);

    public static Report Run(StateFolder state, IFactSource<BlockFolderQuery, BlockFolders> folders, CheckMode? mode = null) {
        var report = new Report();
        report.Describe("state", state.Folder);
        try {
            var settings = state.ReadBlock();
            var targets = settings.Targets;
            if (targets.Count < 2) {
                Run(AppModels.Load(state, settings, null, mode), folders, report);
                return report;
            }
            report.Describe("targets", string.Join(", ", targets));
            foreach (var target in targets) {
                var one = new Report();
                Run(AppModels.Load(state, settings, null, mode, target), folders, one);
                report.Join(one);
            }
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or InvalidOperationException) {
            report.Fail(e.Message);
        }
        return report;
    }

    // The check of one block from State/. In the build job (Projects given), a block with no snapshot in State/ is not checked:
    // the analyzer of its projects writes no snapshot (no .umpireconfig). With no compile (--model true), it is a failure.
    public static Report Run(StateFiles state, StateInput input, IFactSource<BlockFolderQuery, BlockFolders> folders) {
        var report = new Report();
        report.Describe("state", state.Folder);
        try {
            var own = StateModel.OwnOf(state, input.Block, input.Projects);
            if (own.Count == 0 && input.Projects is null) {
                report.Fail($"{state.Layout.Snapshots} has no snapshot of the block {input.Block}. Build the block first");
                return report;
            }
            if (own.Count == 0) {
                report.Describe("skipped", $"State/ has no snapshot of the block {input.Block}");
                return report;
            }
            var targets = own.Select(s => s.Snapshot.Target).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(t => t, StringComparer.Ordinal).ToList();
            if (targets.Count < 2) {
                Run(StateModel.Load(state, input), folders, report);
                return report;
            }
            report.Describe("targets", string.Join(", ", targets));
            foreach (var target in targets) {
                var one = new Report();
                Run(StateModel.Load(state, input with { Target = target }), folders, one);
                report.Join(one);
            }
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or InvalidOperationException) {
            report.Fail(e.Message);
        }
        return report;
    }
    static void Run(AppModel app, IFactSource<BlockFolderQuery, BlockFolders> folders, Report report) =>
        ModelCheck.Run(app, folders.Read(new BlockFolderQuery(app.Block, BlockPlaceCheck.Patterns(app))), report);
}
