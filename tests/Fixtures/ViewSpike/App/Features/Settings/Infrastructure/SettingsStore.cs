namespace ViewSpike.Features.Settings.Infrastructure;

using ViewSpike.Features.Settings.Domain;

public sealed class SettingsStore {
    public UserSettings Current { get; set; } = UserSettings.Default;
}
