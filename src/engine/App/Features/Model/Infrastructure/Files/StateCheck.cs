namespace Umpire.CheckModel;

using Operations.Domain.Shared;

public static class StateCheck {
    // The check of one block from State/. In the build job (Projects given), a block with no facts file in State/ is not checked:
    // the analyzer of its projects writes no facts file (no .umpireconfig). With no compile (--model true), it is a failure.
    public static Report Run(StateFiles state, StateInput input, IEnumerable<ArchCheck> checks) {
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
                report.Add(NotChecked(
                    input.Block, "State/ has no facts of its projects. Build them with the Umpire analyzer"));
                return report;
            }
            var targets = own.Select(s => s.ProjectFacts.Target).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(t => t, StringComparer.Ordinal).ToList();
            if (targets.Count < 2) {
                var app = StateModel.Load(state, input);
                report.Use(app);
                ModelCheck.Run(checks, app, report);
                return report;
            }
            report.Describe("targets", string.Join(", ", targets));
            foreach (var target in targets) {
                report.Join(Check(checks, StateModel.Load(state, input with { Target = target })));
            }
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or InvalidOperationException) {
            report.Fail(e.Message);
        }
        return report;
    }

    public static Finding NotChecked(string block, string reason) =>
        new(DataCodes.NotChecked, FindingSeverity.Warning, $"The block {block} was not checked: {reason}.") {
            Kind = FindingKind.Data,
        };

    static Report Check(IEnumerable<ArchCheck> checks, CheckInput app) {
        var report = Report.Of(app);
        ModelCheck.Run(checks, app, report);
        return report;
    }
}
