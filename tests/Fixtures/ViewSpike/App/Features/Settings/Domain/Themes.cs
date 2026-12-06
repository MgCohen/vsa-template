namespace ViewSpike.Features.Settings.Domain;

public static class Themes {
    public const string System = "system";
    public const string Light = "light";
    public const string Dark = "dark";

    public static IReadOnlyList<string> All { get; } = [System, Light, Dark];

    public static bool IsKnown(string theme) => All.Contains(theme);
}
