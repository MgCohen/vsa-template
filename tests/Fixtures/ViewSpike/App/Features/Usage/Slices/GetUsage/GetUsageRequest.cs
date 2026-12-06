namespace ViewSpike.Features.Usage.Slices.GetUsage;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Contracts.Requests;

public sealed record GetUsageRequest : IRequest<GetUsageResponse> {
    public static Effect Effect => Effect.Read;
}
