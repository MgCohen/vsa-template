namespace Umpire.Config;

internal sealed class StatePaths : IUmpireOptions {
    public string? State { get; set; }

    public string Facts { get; set; } = StateLayout.FactsFolder;

    public string Definitions { get; set; } = StateLayout.DefinitionsFolder;

    public string Stamps { get; set; } = StateLayout.StampsFolder;

    public string? Artifacts { get; set; }

    public ConfigKey Key => RootConfig.Paths;

    public static StatePaths Of(UmpireConfig config) => config.Get<StatePaths>();
}
