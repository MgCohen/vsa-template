namespace StateHelpers;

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
        var definitions = DefinitionFiles.In(JsonFiles.Default, Layout);
        definitions.Touches = true;
        definitions.Add(new DefinitionEntry(definition, data));
        definitions.SaveChangesAsync(CancellationToken.None).GetAwaiter().GetResult();
        return definitions.FileOf(definition);
    }

    public bool Save(ProjectFacts facts) => StateText.Save(FactsFileOf(facts.Project), facts, Block);

    public CheckInput Load(string definition, StateInput? input = null) =>
        StateModel.Load(Files, (input ?? new StateInput(Block)) with { Selected = definition });

    public Report Check(string definition, StateInput? input = null) =>
        StateCheck.Run(Files, (input ?? new StateInput(Block)) with { Selected = definition }, ModelChecks.All);

    public void Dispose() => TempFolder.Delete(root);
}
