namespace Umpire.Config;

internal sealed class StatePaths {
    public const string Table = "umpire.paths";

    public string State { get; set; } = RootConfig.DefaultStatePath;

    public string Facts { get; set; } = StateLayout.FactsFolder;

    public string Definitions { get; set; } = StateLayout.DefinitionsFolder;

    public string Stamps { get; set; } = StateLayout.StampsFolder;

    public static StatePaths Of(UmpireConfig config) => config.Get<StatePaths>(Table) ?? new StatePaths();
}
