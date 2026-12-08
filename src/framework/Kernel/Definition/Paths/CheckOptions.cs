namespace Umpire.Config;

using Umpire.IO;

internal sealed record CheckOptions : IUmpireOptions {
    public string? Mode { get; init; }

    public string? References { get; init; }

    public string? IgnoredFolders { get; init; }

    public bool ProjectChecks { get; init; } = true;

    public ConfigKey Key => RootConfig.Check;

    public IReadOnlyList<string> IgnoredFolderList => [.. UmpireConfig.List(IgnoredFolders).Select(PathText.Normal)];

    public static CheckOptions In(string block) => UmpireConfig.In(block).Get<CheckOptions>();

    public static CheckOptions Of(UmpireConfig config) => config.Get<CheckOptions>();
}
