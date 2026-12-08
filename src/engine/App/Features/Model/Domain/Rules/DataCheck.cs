namespace Umpire.CheckModel;

using Operations.Domain.Shared;

public sealed class DataCheck : ArchCheck {
    const string Fix = "Build the project again, for example with dotnet build --no-incremental.";

    static readonly Code noFacts = new(DataCodes.NoFacts, "The facts of a project cannot be read");
    static readonly Code oldFacts = new(DataCodes.OldFacts, "The facts of a project are old");
    static readonly Code sharedFolder = new(DataCodes.SharedFolder, "A type fits two parts that share one folder");
    static readonly Code otherVersion = new(DataCodes.OtherVersion, "A definition file has another version");

    // The key of the fix data of UMP030808: the ids of the parts that share the folder, with commas.
    public const string PartsKey = "parts";

    public override IReadOnlyList<Code> Codes => [noFacts, oldFacts, sharedFolder, otherVersion];

    public override bool OnCompile => false;

    public static string Text(BaseConflict conflict) =>
        $"The facts of {conflict.Type.FullName} ({conflict.Type.Assembly}) have two base types: {conflict.Kept.FullName} in "
        + $"{conflict.KeptSource} and {conflict.Other.FullName} in {conflict.OtherSource}. The check uses {conflict.Kept.FullName}. "
        + $"One facts file is old. {Fix}";

    public static string? BlockText(Trust trust) => trust.BlockProblem is { } problem
        ? $"The definition or the block file is old: {problem}. Each finding is a warning. Write the files again."
        : null;

    public static string Text(LoadedFacts library) =>
        $"The library facts of {library.ProjectFacts.Project} are old or have no mark of their DLL. Write them again.";

    public static string OldText(string project) => $"The data of {project} is old, so a finding that uses it is a warning. {Fix}";

    public static string Text(FactsProblem problem) =>
        $"The facts of {problem.Project} ({problem.File}) cannot be read: {problem.Reason} "
        + $"The check has no types of {problem.Project}. {Fix}";

    public static string Text(SkippedDefinition skipped) =>
        $"The definition file {skipped.File} has version {skipped.Version}, and the check reads only version "
        + $"{DefinitionData.CurrentVersion}. The check does not use it. Build its block again, or delete the file.";

    public override void Check(CheckInput input, Report report) {
        Check(input.Trust, report);
        foreach (var skipped in input.Trust.SkippedDefinitions) {
            report.Add(new Finding(DataCodes.OtherVersion, FindingSeverity.Warning, Text(skipped), skipped.File) {
                Kind = FindingKind.Data,
            });
        }
        foreach (var conflict in input.Model.Map.Conflicts) {
            report.Add(new Finding(DataCodes.SharedFolder, FindingSeverity.Warning, conflict.Text, conflict.File, Subject: conflict.Type) {
                Kind = FindingKind.Data,
                Data = new Dictionary<string, string> { [PartsKey] = string.Join(",", conflict.Parts.Select(p => p.Id)) },
            });
        }
    }

    static void Check(Trust trust, Report report) {
        foreach (var problem in trust.Problems) {
            Add(report, DataCodes.NoFacts, Text(problem), null);
        }
        foreach (var facts in trust.Saved) {
            foreach (var file in trust.OldFiles(facts)) {
                Add(report, DataCodes.OldFacts,
                    $"The facts of {facts.ProjectFacts.Project} are old: the file changed after the last build of the project. {Fix}",
                    file);
            }
        }
        foreach (var library in trust.OldLibraries) {
            Add(report, DataCodes.OldFacts,
                Text(library), null);
        }
        foreach (var conflict in trust.Conflicts) {
            Add(report, DataCodes.OldFacts, Text(conflict), null);
        }
        if (BlockText(trust) is { } text) {
            Add(report, DataCodes.OldFacts, text, null);
        }
    }

    static void Add(Report report, string code, string text, string? file) {
        report.Doubt();
        report.Add(new Finding(code, FindingSeverity.Warning, text, file) { Kind = FindingKind.Data });
    }
}
