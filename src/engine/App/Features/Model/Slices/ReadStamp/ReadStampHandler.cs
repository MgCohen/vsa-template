namespace Model.Slices.ReadStamp;

using Operations.Infrastructure;
using Umpire.CheckModel;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

sealed class ReadStampHandler(RunOptions options) : CommandHandler<ReadStampCommand, StampState> {
    public override Task<Result<StampState>> HandleAsync(IEnvelope<ReadStampCommand> envelope) {
        var command = envelope.Message;
        if (options.State is not { } state || options.Stamps is not { } stamps || options.Root is not { } root) {
            return Task.FromResult<Result<StampState>>(StampScope.NoState(command.Block));
        }
        var scope = StampScope.Of(command.Block, state, stamps, root, options.Configs);
        if (command.OnlyDefinition) {
            return Task.FromResult<Result<StampState>>(scope.ReadDefinition(command.Definition));
        }
        StampFiles.Clean(scope.Folder, scope.Root);
        return Task.FromResult<Result<StampState>>(scope.Read(command.Definition));
    }
}
