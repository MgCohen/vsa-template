namespace Umpire.CheckModel;

public static class ModelCheck {
    public static void Run(IEnumerable<ArchCheck> checks, Architecture app, Report report) {
        var input = app.Slim;
        report.Describe("definition", input.Model.Inputs.Definition.NameType.FullName);
        report.Describe("projects", string.Join(", ", input.Trust.Own.Select(s => s.ProjectFacts.Project)));
        report.Describe("types", input.Model.Types.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
        ArchCheck.Run(checks, app, report, compile: false);
        if (!report.IsComplete) {
            report.Add(new Finding(DataCodes.NotComplete, Severity.Warning,
                "The check is not complete: some data is old or missing, so a finding can be wrong or missing. Build all projects, and run the check again."));
        }
    }
}
