namespace Umpire.Config;

public sealed class StateLayout {
    public const string DefinitionsFolder = "Definitions";
    public const string FactsFolder = "Facts";
    public const string StampsFolder = "Stamps";
    public const string DefinitionExtension = ".definition.json";
    public const string FactsExtension = ".facts.json";
    const char FrameworkSeparator = ';';

    public StateLayout(string folder) {
        Folder = Path.GetFullPath(folder);
    }

    public string Folder { get; }

    public string Definitions => Path.Combine(Folder, DefinitionsFolder);

    public string Facts => Path.Combine(Folder, FactsFolder);

    public string Stamps => Path.Combine(Folder, StampsFolder);

    public static string DefinitionFileName(string fullTypeName) => fullTypeName + DefinitionExtension;

    public static string FactsFileName(string assembly, string? targetFrameworks, string? targetFramework) =>
        FrameworkCount(targetFrameworks) > 1 && targetFramework is { Length: > 0 } framework
            ? assembly + "." + framework.Trim() + FactsExtension
            : assembly + FactsExtension;

    public string DefinitionFile(string fullTypeName) =>
        Path.Combine(Definitions, DefinitionFileName(fullTypeName));

    public string FactsFile(string assembly, string? targetFrameworks, string? targetFramework) =>
        Path.Combine(Facts, FactsFileName(assembly, targetFrameworks, targetFramework));

    static int FrameworkCount(string? targetFrameworks) => targetFrameworks is null
        ? 0
        : targetFrameworks.Split(FrameworkSeparator).Count(value => value.Trim().Length > 0);
}
