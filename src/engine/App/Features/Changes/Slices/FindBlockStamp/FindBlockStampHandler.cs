namespace Changes.Slices.FindBlockStamp;

using Changes.Domain.Shared;
using Changes.Infrastructure;
using Model.Slices.ReadStamp;
using Operations.Infrastructure;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

sealed class FindBlockStampHandler(IBus bus, RunOptions options) : CommandHandler<FindBlockStampCommand, BlockStampResult> {
    public override async Task<Result<BlockStampResult>> HandleAsync(IEnvelope<FindBlockStampCommand> envelope) {
        var command = envelope.Message;
        var block = command.Block;
        var state = await bus.Publish(new ReadStampCommand(block.Folder, block.Definition?.FullName), envelope.Cancellation);
        if (!state.IsSuccess) {
            return state.Error!;
        }
        if (!state.Value.HasState || options.Root is not { } root) {
            return new BlockStampResult([], false, null);
        }
        var bin = StampBin.Of(block, command.Bin, root, options.IgnoredFolders, options.Definitions);
        var inputs = StampInputs.Of(state.Value, EngineBuild.Id(), StampRun.Of(command.Run, root, options), block.Key, bin);
        var same = state.Value.Saved is { } saved && saved.Id == state.Value.Path && saved.Value == inputs.Value();
        return new BlockStampResult([], same, inputs);
    }
}
