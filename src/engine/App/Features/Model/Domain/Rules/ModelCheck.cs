namespace Umpire.CheckModel;

using BlockFolders = Umpire.Architecture.BlockFolders;

public static class ModelCheck {
    public static IReadOnlyList<ArchCheck> Checks { get; } = [new LocationCheck(), new ContentCheck(), new AreCheck(), new ReferenceCheck()];

    public static void Run(Architecture app, BlockFolders folders, Report report) {
        report.Describe("definition", app.Definition.Name);
        report.Describe("projects", string.Join(", ", app.Facts.Select(s => s.ProjectFacts.Project)));
        report.Describe("types", app.Types.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
        DataCheck.Run(app, report);
        ArchCheck.Run(Checks, app, report, compile: false);
        BlockPlaceCheck.Run(app, folders, report);
        if (!report.IsComplete) {
            report.Add(new Finding(DataCodes.NotComplete, Severity.Warning,
                "The check is not complete: some data is old or missing, so a finding can be wrong or missing. Build all projects, and run the check again."));
        }
    }
}
