namespace CheckModel.Tests;

using StateHelpers;
using Umpire.CheckModel;

sealed class TempState : IDisposable {
    public const string Architecture = "Sample.Layers";

    public StateBlock State { get; } = new();

    public string Block => State.Block;

    public AppModel Load(Definition definition, params FileFacts[] files) {
        Save(definition, files);
        return Load();
    }

    public void Save(Definition definition, params FileFacts[] files) {
        SampleState.Save(State.Layout.Folder, Architecture, definition);
        State.Save(Snapshot.Of("Sample", files));
    }

    public AppModel Load(StateInput? input = null) => State.Load(Architecture, (input ?? new StateInput(Block)) with { Mode = input?.Mode ?? CheckMode.Error });

    public void Dispose() => State.Dispose();
}
