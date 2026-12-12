namespace StateHelpers;

using Facts.Infrastructure.Json;
using Umpire.CheckModel;

static class StateText {
    public static string Write(ProjectFacts facts) => FactsText.Write(FactsWriter.Document(facts, IdOf(facts)));

    public static bool Save(string file, ProjectFacts facts) => FactsFile.Save(file, IdOf(facts), facts);

    public static bool Save(string file, ProjectFacts facts, string root) =>
        Save(file, root.Length == 0 ? facts : FactsFile.RelativeTo(facts, root));

    public static string Definition(DefinitionData data) =>
        JsonFiles.Default.Write(DefinitionEntry.Of(data), DefinitionFiles.Lines);

    public static string Definition(string id, DefinitionData data) =>
        JsonFiles.Default.Write(new DefinitionEntry(id, data), DefinitionFiles.Lines);

    static FactsId IdOf(ProjectFacts facts) => new(facts.Project, facts.Target);
}
