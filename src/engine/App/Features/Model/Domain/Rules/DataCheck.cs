namespace Umpire.CheckModel;

public sealed class DataCheck : ArchCheck {
    const string Fix = "Build the project again, for example with dotnet build --no-incremental.";

    static readonly Code noFacts = new(DataCodes.NoFacts, "The facts of a project cannot be read");
    static readonly Code oldFacts = new(DataCodes.OldFacts, "The facts of a project are old");

    public override IReadOnlyList<Code> Codes => [noFacts, oldFacts];

    public override bool OnCompile => false;

    public static string Text(BaseConflict conflict) =>
        $"The facts of {conflict.Type.FullName} ({conflict.Type.Assembly}) have two base types: {conflict.Kept.FullName} in "
        + $"{conflict.KeptSource} and {conflict.Other.FullName} in {conflict.OtherSource}. The check uses {conflict.Kept.FullName}. "
        + $"One facts file is old. {Fix}";

    public static string? BlockText(Architecture app) => app.Trust.BlockProblem is { } problem
        ? $"The definition or the block file is old: {problem}. Each finding is a warning. Write the files again."
        : null;

    public static string Text(LoadedFacts library) =>
        $"The library facts of {library.ProjectFacts.Project} are old or have no mark of their DLL. Write them again.";

    public static string OldText(string project) => $"The data of {project} is old, so a finding that uses it is a warning. {Fix}";

    public static string Text(FactsProblem problem) =>
        $"The facts of {problem.Project} ({problem.File}) cannot be read: {problem.Reason} "
        + $"The check has no types of {problem.Project}. {Fix}";

    public override void Check(Architecture app, Report report) {
        foreach (var problem in app.Problems) {
            Add(report, DataCodes.NoFacts, Text(problem), null);
        }
        foreach (var facts in app.Saved) {
            foreach (var file in Freshness.OldFiles(facts, app.Files)) {
                Add(report, DataCodes.OldFacts,
                    $"The facts of {facts.ProjectFacts.Project} are old: the file changed after the last build of the project. {Fix}",
                    file);
            }
        }
        foreach (var library in app.Trust.OldLibraries) {
            Add(report, DataCodes.OldFacts,
                Text(library), null);
        }
        foreach (var conflict in app.BaseConflicts) {
            Add(report, DataCodes.OldFacts, Text(conflict), null);
        }
        if (BlockText(app) is { } text) {
            Add(report, DataCodes.OldFacts, text, null);
        }
    }

    static void Add(Report report, string code, string text, string? file) {
        report.Doubt();
        report.Add(new Finding(code, Severity.Warning, text, file));
    }
}
