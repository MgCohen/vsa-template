namespace ViewSpike.Features.Settings.Slices.GetSettings;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Contracts.Requests;

public sealed record GetSettingsRequest : IRequest<GetSettingsResponse> {
    public static Effect Effect => Effect.Read;
}
