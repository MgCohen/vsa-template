namespace Model.Slices.ReadStamp;

using Operations.Infrastructure;
using Umpire.CheckModel;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

sealed class ReadStampHandler(RunOptions options) : CommandHandler<ReadStampCommand, StampState> {
    public override Task<Result<StampState>> HandleAsync(IEnvelope<ReadStampCommand> envelope) {
        var command = envelope.Message;
        var scope = StampScope.Of(command.Block, options.State, options.BlockStamps(BlockPath.Full(command.Block)));
        StampFiles.Clean(scope.Folder, scope.Root);
        return Task.FromResult<Result<StampState>>(scope.Read(command.Definition));
    }
}
