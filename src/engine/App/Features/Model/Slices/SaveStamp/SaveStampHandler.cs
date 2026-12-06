namespace Model.Slices.SaveStamp;

using Facts.Infrastructure.Json;
using Umpire.CheckModel;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

sealed class SaveStampHandler(JsonFiles files) : CommandHandler<SaveStampCommand, string> {
    public override Task<Result<string>> HandleAsync(IEnvelope<SaveStampCommand> envelope) {
        var command = envelope.Message;
        var stamps = StampFiles.In(files, Path.GetDirectoryName(command.File)!);
        return Task.FromResult<Result<string>>(StampFiles.Write(stamps, command.Stamp));
    }
}
