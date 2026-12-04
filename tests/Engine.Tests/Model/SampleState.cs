namespace CheckModel.Tests;

using Umpire.CheckModel;
using Umpire.Config;

static class SampleState {
    public const string DefinitionProject = "Sample.Definition";
    public const string NoSuchSource = "Definition/NoSuchSource.cs";

    public static void Save(string state, string name, Definition definition, IReadOnlyList<string>? sources = null) {
        var layout = new StateLayout(state);
        var data = SampleData.Of(definition);
        var concepts = SampleData.Concepts(data).Select(concept => new TypeFacts(
            concept, new TypeLocation(concept.Namespace, 1, 1),
            new TypeContent(TypeKind.Class, MemberAccess.Public, false, false, true, true, false, false, false, [], [], [], [concept], [], [], [], []),
            [])).ToList();
        var files = (sources ?? [NoSuchSource]).Select((path, i) => new FileFacts(path, "", 0, false, i == 0 ? concepts : [])).ToList();
        var facts = layout.SnapshotFile(DefinitionProject, null, null);
        StateFolder.SaveSnapshot(facts, Snapshot.Of(DefinitionProject, files) with { Block = "." });
        var file = layout.ArchitectureFile(name);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, data.Write());
        File.SetLastWriteTimeUtc(file, File.GetLastWriteTimeUtc(facts).AddSeconds(1));
    }
}
