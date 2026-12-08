namespace Umpire.Config;

internal sealed class StateLayout {
    public const string DefinitionsFolder = "Definitions";
    public const string FactsFolder = "Facts";
    public const string StampsFolder = "Stamps";
    public const string DefinitionExtension = ".definition.json";
    public const string FactsExtension = ".facts.json";
    public const string StampExtension = ".stamp";
    const char FrameworkSeparator = ';';

    public StateLayout(string folder, StatePaths? paths = null) {
        Folder = Path.GetFullPath(folder);
        Paths = paths ?? new StatePaths();
    }

    public string Folder { get; }

    public StatePaths Paths { get; }

    public string Definitions => Path.GetFullPath(Path.Combine(Folder, Paths.Definitions));

    public string Facts => Path.GetFullPath(Path.Combine(Folder, Paths.Facts));

    public string Stamps => Path.GetFullPath(Path.Combine(Folder, Paths.Stamps));

    public static StateLayout For(string folder, string? root = null) =>
        new(folder, (RootConfig.OwnerOf(folder) ?? (root is null ? null : RootConfig.Find(root)))?.StatePaths);

    public static string DefinitionFileName(string fullTypeName) => fullTypeName + DefinitionExtension;

    public static string FactsFileName(string assembly, string? targetFrameworks, string? targetFramework) =>
        FactsTargetOf(targetFrameworks, targetFramework) is { } framework
            ? assembly + "." + framework + FactsExtension
            : assembly + FactsExtension;

    public static string? FactsTargetOf(string? targetFrameworks, string? targetFramework) =>
        FrameworkCount(targetFrameworks) > 1 && targetFramework is { Length: > 0 } framework ? framework.Trim() : null;

    public string DefinitionFile(string fullTypeName) =>
        Path.Combine(Definitions, DefinitionFileName(fullTypeName));

    public string FactsFile(string assembly, string? targetFrameworks, string? targetFramework) =>
        Path.Combine(Facts, FactsFileName(assembly, targetFrameworks, targetFramework));

    static int FrameworkCount(string? targetFrameworks) => targetFrameworks is null
        ? 0
        : targetFrameworks.Split(FrameworkSeparator).Count(value => value.Trim().Length > 0);
}
