namespace Changes.Slices.WriteBlockStamp;

using Umpire.CheckModel;
using Changes.Domain.Shared;
using Model.Slices.ReadStamp;
using Model.Slices.SaveStamp;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

sealed class WriteBlockStampHandler(IBus bus) : CommandHandler<WriteBlockStampCommand, StampResult> {
    public override async Task<Result<StampResult>> HandleAsync(IEnvelope<WriteBlockStampCommand> envelope) {
        var command = envelope.Message;
        var block = command.Block;
        var read = new ReadStampCommand(block.Folder, block.Definition?.FullName, OnlyDefinition: true);
        var state = await bus.Publish(read, envelope.Cancellation);
        if (!state.IsSuccess) {
            return state.Error!;
        }
        var value = (command.Inputs with { Definition = state.Value.Definition }).Value();
        var save = new SaveStampCommand(state.Value.File, new StampRecord(state.Value.Path, value));
        var file = await bus.Publish(save, envelope.Cancellation);
        if (!file.IsSuccess) {
            return file.Error!;
        }
        return new StampResult(file.Value, value);
    }
}
