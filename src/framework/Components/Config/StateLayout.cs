namespace Umpire.Config;

public sealed class StateLayout {
    public const string DefinitionsFolder = "Definitions";
    public const string SnapshotsFolder = "Snapshots";
    public const string StampsFolder = "Stamps";
    public const string DefinitionExtension = ".definition.json";
    public const string SnapshotExtension = ".snapshot.json";
    const char FrameworkSeparator = ';';

    public StateLayout(string folder) {
        Folder = Path.GetFullPath(folder);
    }

    public string Folder { get; }

    public string Definitions => Path.Combine(Folder, DefinitionsFolder);

    public string Snapshots => Path.Combine(Folder, SnapshotsFolder);

    public string Stamps => Path.Combine(Folder, StampsFolder);

    public static string DefinitionFileName(string fullTypeName) => fullTypeName + DefinitionExtension;

    public static string SnapshotFileName(string assembly, string? targetFrameworks, string? targetFramework) =>
        FrameworkCount(targetFrameworks) > 1 && targetFramework is { Length: > 0 } framework
            ? assembly + "." + framework.Trim() + SnapshotExtension
            : assembly + SnapshotExtension;

    public string DefinitionFile(string fullTypeName) =>
        Path.Combine(Definitions, DefinitionFileName(fullTypeName));

    public string SnapshotFile(string assembly, string? targetFrameworks, string? targetFramework) =>
        Path.Combine(Snapshots, SnapshotFileName(assembly, targetFrameworks, targetFramework));

    static int FrameworkCount(string? targetFrameworks) => targetFrameworks is null
        ? 0
        : targetFrameworks.Split(FrameworkSeparator).Count(value => value.Trim().Length > 0);
}
