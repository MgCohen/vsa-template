namespace ViewSpike.Features.Usage.Slices.GetUsage;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;
using ViewSpike.Features.Usage.Infrastructure;

sealed class GetUsageHandler(UsageMeter meter) : RequestHandler<GetUsageRequest, GetUsageResponse> {
    public override Task<Result<GetUsageResponse>> HandleAsync(IEnvelope<GetUsageRequest> envelope) =>
        Task.FromResult<Result<GetUsageResponse>>(new GetUsageResponse(meter.UsedMegabytes, meter.QuotaMegabytes));
}
