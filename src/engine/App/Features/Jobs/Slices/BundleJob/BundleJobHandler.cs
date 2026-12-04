namespace Jobs.Slices.BundleJob;

using Model.Slices.BundleFacts;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;

sealed class BundleJobHandler(IBus bus, OperationLog log) : RequestHandler<BundleJobRequest, BundleJobReport> {
    public override async Task<Result<BundleJobReport>> HandleAsync(IEnvelope<BundleJobRequest> envelope) {
        var job = envelope.Message;
        var written = await bus.Publish(new BundleFactsCommand(job.Sources, job.Bin), envelope.Cancellation);
        if (written.Error is { } error) {
            return error;
        }
        return new BundleJobReport(ReportMode.Error, [.. log.Findings]);
    }
}
