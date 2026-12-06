namespace Umpire.Config;

public sealed class StatePaths {
    public const string Table = "umpire.paths";
    public const string Value = "{value}";
    const string Any = "*";

    public string State { get; set; } = RootConfig.DefaultStatePath;

    public string Facts { get; set; } = StateLayout.FactsFolder + "/" + Value + StateLayout.FactsExtension;

    public string Definitions { get; set; } =
        StateLayout.DefinitionsFolder + "/" + Value + StateLayout.DefinitionExtension;

    public string Stamps { get; set; } = StateLayout.StampsFolder + "/" + Value + StateLayout.StampExtension;

    public static StatePaths Of(UmpireConfig config) => config.Get<StatePaths>(Table) ?? new StatePaths();

    public static string FolderOf(string pattern) => Path.GetDirectoryName(pattern) ?? "";

    public static string FileOf(string pattern, string value) => Path.GetFileName(pattern).Replace(Value, value);

    public static string SearchOf(string pattern) => Path.GetFileName(pattern).Replace(Value, Any);
}
