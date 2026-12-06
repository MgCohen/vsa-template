namespace ViewSpike.Features.Settings.Presenters;

public sealed class SettingsDraft {
    public string Theme { get; set; } = "";
    public bool Compact { get; set; }
    public string Signature { get; set; } = "";
}
