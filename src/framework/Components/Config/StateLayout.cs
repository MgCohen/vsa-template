namespace Umpire.Config;

public sealed class StateLayout {
    public const string ArchitecturesFolder = "Architectures";
    public const string SnapshotsFolder = "Snapshots";
    public const string StampsFolder = "Stamps";
    public const string ArchitectureExtension = ".architecture.json";
    public const string SnapshotExtension = ".snapshot.json";
    const char FrameworkSeparator = ';';

    public StateLayout(string folder) {
        Folder = Path.GetFullPath(folder);
    }

    public string Folder { get; }

    public string Architectures => Path.Combine(Folder, ArchitecturesFolder);

    public string Snapshots => Path.Combine(Folder, SnapshotsFolder);

    public string Stamps => Path.Combine(Folder, StampsFolder);

    public static string ArchitectureFileName(string fullTypeName) => fullTypeName + ArchitectureExtension;

    public static string SnapshotFileName(string assembly, string? targetFrameworks, string? targetFramework) =>
        FrameworkCount(targetFrameworks) > 1 && targetFramework is { Length: > 0 } framework
            ? assembly + "." + framework.Trim() + SnapshotExtension
            : assembly + SnapshotExtension;

    public string ArchitectureFile(string fullTypeName) =>
        Path.Combine(Architectures, ArchitectureFileName(fullTypeName));

    public string SnapshotFile(string assembly, string? targetFrameworks, string? targetFramework) =>
        Path.Combine(Snapshots, SnapshotFileName(assembly, targetFrameworks, targetFramework));

    static int FrameworkCount(string? targetFrameworks) => targetFrameworks is null
        ? 0
        : targetFrameworks.Split(FrameworkSeparator).Count(value => value.Trim().Length > 0);
}
