namespace Umpire.CheckModel;

using Facts.Infrastructure;
using BlockFolders = Umpire.Architecture.BlockFolders;

public static class StateCheck {
    // The check of one block from State/. In the build job (Projects given), a block with no facts file in State/ is not checked:
    // the analyzer of its projects writes no facts file (no .umpireconfig). With no compile (--model true), it is a failure.
    public static Report Run(
        StateFiles state, StateInput input, IFactSource<BlockFolderQuery, BlockFolders> folders, IEnumerable<ArchCheck> checks) {
        var report = new Report();
        report.Describe("state", state.Folder);
        try {
            var ignored = StateModel.Config(input, BlockPath.Full(input.Block), state).IgnoredFolders;
            var own = StateModel.OwnOf(state, input.Block, input.Projects, ignored);
            if (own.Count == 0 && input.Projects is null) {
                report.Fail($"{state.Layout.Facts} has no facts of the block {input.Block}. Build the block first");
                return report;
            }
            if (own.Count == 0) {
                report.Describe("skipped", $"State/ has no facts of the block {input.Block}");
                return report;
            }
            var targets = own.Select(s => s.ProjectFacts.Target).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(t => t, StringComparer.Ordinal).ToList();
            if (targets.Count < 2) {
                Run(StateModel.Load(state, input), folders, checks, report);
                return report;
            }
            report.Describe("targets", string.Join(", ", targets));
            foreach (var target in targets) {
                var one = new Report();
                Run(StateModel.Load(state, input with { Target = target }), folders, checks, one);
                report.Join(one);
            }
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or InvalidOperationException) {
            report.Fail(e.Message);
        }
        return report;
    }
    static void Run(
        Architecture app, IFactSource<BlockFolderQuery, BlockFolders> folders, IEnumerable<ArchCheck> checks, Report report) =>
        ModelCheck.Run(checks, app, folders.Read(new BlockFolderQuery(app.Block, BlockPlaceCheck.Patterns(app))), report);
}
