namespace Model.Slices.SaveStamp;

using Umpire.CheckModel;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

sealed class SaveStampHandler : CommandHandler<SaveStampCommand, string> {
    public override Task<Result<string>> HandleAsync(IEnvelope<SaveStampCommand> envelope) {
        var command = envelope.Message;
        return Task.FromResult<Result<string>>(StampFiles.Write(command.File, command.Stamp));
    }
}
