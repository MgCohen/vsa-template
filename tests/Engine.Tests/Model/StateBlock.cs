namespace StateHelpers;

using Facts.Infrastructure;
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

    public string SnapshotFile(string project) => Layout.SnapshotFile(project, null, null);

    public string Save(string architecture, DefinitionData data) {
        var file = Layout.ArchitectureFile(architecture);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, data.Write());
        return file;
    }

    public bool Save(Snapshot snapshot) => FactsFile.Save(SnapshotFile(snapshot.Project), snapshot with { Block = snapshot.Block ?? "." });

    public Architecture Load(string architecture, StateInput? input = null) =>
        StateModel.Load(Files, (input ?? new StateInput(Block)) with { Selected = architecture });

    public Report Check(string architecture, StateInput? input = null) =>
        StateCheck.Run(Files, (input ?? new StateInput(Block)) with { Selected = architecture }, new BlockFolderSource());

    public void Dispose() => TempFolder.Delete(root);
}
