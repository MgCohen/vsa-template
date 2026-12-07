namespace SampleApp.Features.SampleModule.Slices.GetStatus;

using Umpire.Messages.Contracts;

public sealed record GetStatusRequest : IRequest<GetStatusResponse> {
    public static Effect Effect => Effect.Read;
}
