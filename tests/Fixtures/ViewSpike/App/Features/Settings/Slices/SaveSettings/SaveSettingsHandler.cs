namespace ViewSpike.Features.Settings.Slices.SaveSettings;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;
using ViewSpike.Features.Settings.Domain;
using ViewSpike.Features.Settings.Infrastructure;

sealed class SaveSettingsHandler(SettingsStore store) : RequestHandler<SaveSettingsRequest, SaveSettingsResponse> {
    static readonly Error unknownTheme = new("settings.unknown_theme", "Select a theme from the list.");

    public override Task<Result<SaveSettingsResponse>> HandleAsync(IEnvelope<SaveSettingsRequest> envelope) {
        var request = envelope.Message;
        if (!Themes.IsKnown(request.Theme)) {
            return Task.FromResult<Result<SaveSettingsResponse>>(unknownTheme);
        }
        store.Current = new UserSettings(request.Theme, request.Compact, request.Signature.Trim());
        return Task.FromResult<Result<SaveSettingsResponse>>(new SaveSettingsResponse());
    }
}
