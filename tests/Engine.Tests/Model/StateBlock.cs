namespace StateHelpers;

using Facts.Infrastructure;
using Facts.Infrastructure.Json;
using Tests.Shared;
using Umpire.CheckModel;
using Umpire.Config;

sealed class StateBlock : IDisposable {
    readonly string root;

    public StateBlock(string? block = null) {
        root = TempFolder.Create();
        Block = block ?? Directory.CreateDirectory(Path.Combine(root, "block")).FullName;
        Layout = new StateLayout(Path.Combine(root, RootConfig.DefaultStatePath));
    }

    public string Block { get; }
    public StateLayout Layout { get; }
    public IConceptChains? Bridge { get; set; }
    public StateFiles Files => StateFiles.At(Layout.Folder, Block, Bridge);

    public string FactsFileOf(string project) => Layout.FactsFile(project, null, null);

    public string Save(string definition, DefinitionData data) {
        var file = Layout.DefinitionFile(definition);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, DefinitionFiles.Text(JsonFiles.Default, definition, data));
        return file;
    }

    public bool Save(ProjectFacts facts) => FactsFile.Save(FactsFileOf(facts.Project), facts, Block);

    public Architecture Load(string definition, StateInput? input = null) =>
        StateModel.Load(Files, (input ?? new StateInput(Block)) with { Selected = definition });

    public Report Check(string definition, StateInput? input = null) =>
        StateCheck.Run(Files, (input ?? new StateInput(Block)) with { Selected = definition }, ModelChecks.All);

    public void Dispose() => TempFolder.Delete(root);
}
