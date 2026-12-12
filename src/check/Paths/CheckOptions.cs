namespace Umpire.Config;

using Umpire.IO;

internal sealed record CheckOptions : IUmpireOptions {
    public string? Mode { get; init; }

    public string? References { get; init; }

    public string? IgnoredFolders { get; init; }

    public bool ProjectChecks { get; init; } = true;

    public ConfigKey Key => RootConfig.Check;

    public IReadOnlyList<string> IgnoredFolderList => [.. UmpireConfig.List(IgnoredFolders).Select(PathText.Normal)];

    public static CheckOptions In(string block) => Of(UmpireConfig.In(block));

    public static CheckOptions Of(UmpireConfig config) {
        var table = config.Options<CheckOptions>();
        return new() {
            Mode = table.Text("mode"),
            References = table.Text("references"),
            IgnoredFolders = table.Text("ignored_folders"),
            ProjectChecks = table.Flag("project_checks", true),
        };
    }
}
