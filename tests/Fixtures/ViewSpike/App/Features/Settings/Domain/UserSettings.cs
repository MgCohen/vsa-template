namespace ViewSpike.Features.Settings.Domain;

public sealed record UserSettings(string Theme, bool Compact, string Signature) {
    public static UserSettings Default { get; } = new(Themes.System, false, "");
}
