namespace Umpire.Config;

using System.Text.RegularExpressions;

public sealed class StateLayout {
    public const string DefinitionsFolder = "Definitions";
    public const string FactsFolder = "Facts";
    public const string StampsFolder = "Stamps";
    public const string DefinitionExtension = ".definition.json";
    public const string FactsExtension = ".facts.json";
    public const string StampExtension = ".stamp";
    const char FrameworkSeparator = ';';
    const string LibraryExtension = ".json";
    static readonly Regex TargetSuffix =
        new(@"^(?<project>.+)\.(?<target>net\d+(\.\d+)?(-[A-Za-z0-9.]+)?|netstandard\d+\.\d+|netcoreapp\d+\.\d+)$", RegexOptions.Compiled);

    public StateLayout(string folder, StatePaths? paths = null) {
        Folder = Path.GetFullPath(folder);
        Paths = paths ?? new StatePaths();
    }

    public string Folder { get; }

    public StatePaths Paths { get; }

    public string Definitions => Path.Combine(Folder, StatePaths.FolderOf(Paths.Definitions));

    public string Facts => Path.Combine(Folder, StatePaths.FolderOf(Paths.Facts));

    public string Stamps => Path.Combine(Folder, StatePaths.FolderOf(Paths.Stamps));

    public static string DefinitionFileName(string fullTypeName) => fullTypeName + DefinitionExtension;

    public static string FactsFileName(string assembly, string? targetFrameworks, string? targetFramework) =>
        FactsTargetOf(targetFrameworks, targetFramework) is { } framework
            ? assembly + "." + framework + FactsExtension
            : assembly + FactsExtension;

    public static string? FactsTargetOf(string? targetFrameworks, string? targetFramework) =>
        FrameworkCount(targetFrameworks) > 1 && targetFramework is { Length: > 0 } framework ? framework.Trim() : null;

    public static FactsFileParts PartsOf(string file) {
        var name = Path.GetFileName(file);
        var stem = name.EndsWith(FactsExtension, StringComparison.OrdinalIgnoreCase)
            ? name.Substring(0, name.Length - FactsExtension.Length)
            : name.EndsWith(LibraryExtension, StringComparison.OrdinalIgnoreCase) ? name.Substring(0, name.Length - LibraryExtension.Length) : name;
        return TargetSuffix.Match(stem) is { Success: true } match
            ? new FactsFileParts(match.Groups["project"].Value, match.Groups["target"].Value)
            : new FactsFileParts(stem, null);
    }

    public string DefinitionFile(string fullTypeName) =>
        Path.Combine(Definitions, DefinitionFileName(fullTypeName));

    public string FactsFile(string assembly, string? targetFrameworks, string? targetFramework) =>
        Path.Combine(Facts, FactsFileName(assembly, targetFrameworks, targetFramework));

    static int FrameworkCount(string? targetFrameworks) => targetFrameworks is null
        ? 0
        : targetFrameworks.Split(FrameworkSeparator).Count(value => value.Trim().Length > 0);
}
