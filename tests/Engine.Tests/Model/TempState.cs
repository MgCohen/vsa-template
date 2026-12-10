namespace CheckModel.Tests;

using Operations.Domain.Shared;
using StateHelpers;
using Umpire.CheckModel;

sealed class TempState : IDisposable {
    public const string Definition = "Sample.Layers";

    public StateBlock State { get; } = new();

    public string Block => State.Block;

    public CheckInput Load(SampleDefinition definition, params CompiledFile[] files) {
        Save(definition, files);
        return Load();
    }

    public void Save(SampleDefinition definition, params CompiledFile[] files) {
        SampleState.Save(State.Layout.Folder, Definition, definition);
        State.Save(FactsRows.Of("Sample", files));
    }

    public CheckInput Load(StateInput? input = null) => State.Load(Definition, (input ?? new StateInput(Block)) with { Mode = input?.Mode ?? ReportMode.Error });

    public void Dispose() => State.Dispose();
}
