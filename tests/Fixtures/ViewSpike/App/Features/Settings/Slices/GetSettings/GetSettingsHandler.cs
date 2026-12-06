namespace ViewSpike.Features.Settings.Slices.GetSettings;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;
using ViewSpike.Features.Settings.Domain;
using ViewSpike.Features.Settings.Infrastructure;

sealed class GetSettingsHandler(SettingsStore store) : RequestHandler<GetSettingsRequest, GetSettingsResponse> {
    public override Task<Result<GetSettingsResponse>> HandleAsync(IEnvelope<GetSettingsRequest> envelope) {
        var current = store.Current;
        var response = new GetSettingsResponse(current.Theme, current.Compact, current.Signature, Themes.All);
        return Task.FromResult<Result<GetSettingsResponse>>(response);
    }
}
