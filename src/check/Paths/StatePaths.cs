namespace Umpire.Config;

internal sealed class StatePaths : IUmpireOptions {
    public string? State { get; set; }

    public string Facts { get; set; } = StateLayout.FactsFolder;

    public string Definitions { get; set; } = StateLayout.DefinitionsFolder;

    public string? Artifacts { get; set; }

    public ConfigKey Key => RootConfig.Paths;

    public static StatePaths Of(UmpireConfig config) {
        var table = config.Options<StatePaths>();
        return new() {
            State = table.Text("state"),
            Facts = table.Text("facts", StateLayout.FactsFolder),
            Definitions = table.Text("definitions", StateLayout.DefinitionsFolder),
            Artifacts = table.Text("artifacts"),
        };
    }
}
