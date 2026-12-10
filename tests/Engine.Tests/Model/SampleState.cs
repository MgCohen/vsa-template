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
        var concepts = SampleData.Concepts(data).Select(concept => new TypeFacts(
            concept, new TypeLocation(concept.Namespace, 1, 1),
            new TypeContent(TypeKind.Class, MemberAccess.Public, false, false, true, true, false, false, false, [], [], [], [concept], [], [], [], []),
            [])).ToList();
        var files = (sources ?? [NoSuchSource]).Select((path, i) => new CompiledFile(path, false, i == 0 ? concepts : [])).ToList();
        var facts = layout.FactsFile(DefinitionProject, null, null);
        StateText.Save(facts, FactsRows.Of(DefinitionProject, files));
        var file = layout.DefinitionFile(name);
        SafeFile.Write(file, data.Write(name), touches: true);
        File.SetLastWriteTimeUtc(file, File.GetLastWriteTimeUtc(facts).AddSeconds(1));
    }
}
