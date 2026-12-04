namespace Model.Slices.BundleFacts;

using Umpire.CheckModel.Export;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

sealed class BundleFactsHandler : CommandHandler<BundleFactsCommand, BundleFactsResult> {
    public override Task<Result<BundleFactsResult>> HandleAsync(IEnvelope<BundleFactsCommand> envelope) {
        var command = envelope.Message;
        var files = BundleFactsFiles.Write(command.Sources, command.Output);
        return Task.FromResult<Result<BundleFactsResult>>(new BundleFactsResult(files));
    }
}
