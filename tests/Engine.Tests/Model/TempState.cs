namespace CheckModel.Tests;

using StateHelpers;
using Umpire.CheckModel;

sealed class TempState : IDisposable {
    public const string Definition = "Sample.Layers";

    public StateBlock State { get; } = new();

    public string Block => State.Block;

    public Architecture Load(SampleDefinition definition, params FileFacts[] files) {
        Save(definition, files);
        return Load();
    }

    public void Save(SampleDefinition definition, params FileFacts[] files) {
        SampleState.Save(State.Layout.Folder, Definition, definition);
        State.Save(ProjectFacts.Of("Sample", files));
    }

    public Architecture Load(StateInput? input = null) => State.Load(Definition, (input ?? new StateInput(Block)) with { Mode = input?.Mode ?? CheckMode.Error });

    public void Dispose() => State.Dispose();
}
