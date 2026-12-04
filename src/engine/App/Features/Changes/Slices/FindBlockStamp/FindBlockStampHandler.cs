namespace Changes.Slices.FindBlockStamp;

using Changes.Domain.Shared;
using Changes.Infrastructure;
using Model.Slices.ReadStamp;
using Operations.Domain.Shared;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

sealed class FindBlockStampHandler(IBus bus) : CommandHandler<FindBlockStampCommand, BlockStampResult> {
    public override async Task<Result<BlockStampResult>> HandleAsync(IEnvelope<FindBlockStampCommand> envelope) {
        var block = envelope.Message.Block;
        var read = new ReadStampCommand(block.Folder, block.Definition?.FullName);
        var state = await bus.Publish(read, envelope.Cancellation);
        if (!state.IsSuccess) {
            return state.Error!;
        }
        var same = state.Value.Saved is { } saved
            && saved.Value == StampInputs.Of(state.Value, EngineBuild.Id(), block.Key).Value();
        Finding[] findings = same
            ? [new Finding(ChangesCodes.BlockSame, FindingSeverity.Info, Skipped(block.Folder))]
            : [];
        return new BlockStampResult(findings, same);
    }

    static string Skipped(string folder) =>
        $"The block {folder} did not change since its last clean check, so its check did not run.";
}
