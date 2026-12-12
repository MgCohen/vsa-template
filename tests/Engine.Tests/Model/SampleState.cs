namespace CheckModel.Tests;

using StateHelpers;
using Umpire.CheckModel;
using Umpire.Config;
using Umpire.IO;

static class SampleState {
    public const string DefinitionProject = "Sample.Definition";
    public const string NoSuchSource = "Definition/NoSuchSource.cs";

    public static void Save(
        string state, string name, SampleDefinition definition, IReadOnlyList<string>? sources = null) {
        var layout = new StateLayout(state);
        var data = SampleData.Of(definition);
        var concepts = SampleData.Concepts(data).ToList();
        var paths = sources ?? [NoSuchSource];
        var rows = new FactsRows(DefinitionProject);
        foreach (var concept in concepts) {
            rows.Local(concept, Samples.Tags(new Umpire.Architecture.TypeTag.Sealed(), new Umpire.Architecture.TypeTag.Record()), new FileFacts(paths[0], false));
        }
        var facts = layout.FactsFile(DefinitionProject, null, null);
        StateText.Save(facts, rows.Facts(paths.Select((path, i) => new FileFacts(path, false, i == 0 && concepts.Count > 0))));
        var file = layout.DefinitionFile(name);
        SafeFile.Write(file, data.Write(name), touches: true);
        File.SetLastWriteTimeUtc(file, File.GetLastWriteTimeUtc(facts).AddSeconds(1));
    }
}
