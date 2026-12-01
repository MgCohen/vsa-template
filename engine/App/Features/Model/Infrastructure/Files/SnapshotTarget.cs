namespace Umpire.CheckModel;

using Facts.Domain.Shared.Compile;
using Umpire.Config;
using Umpire.Utility;

// The block root is the folder of the nearest .umpireconfig (P-5).
public sealed record SnapshotTarget(
    string File, string Block, string? ProjectFile, string? ConfiguredArchitecture, string BlockFolder, string StateFolder) {
    public static SnapshotTarget? Of(CompileProject project) {
        if (project.ConfigPath is not { Length: > 0 } config
            || Path.GetDirectoryName(Path.GetFullPath(config)) is not { } folder
            || RootConfig.Find(folder) is not { } root) {
            return null;
        }
        var nearest = UmpireConfig.In(folder);
        var model = project.Model;
        return new SnapshotTarget(
            new StateLayout(root.StateFolder).SnapshotFile(project.Name, model.TargetFrameworks, model.Target),
            Relative(root.Folder, folder),
            model.ProjectFile is { Length: > 0 } file ? Relative(root.Folder, file) : null,
            RootConfig.ArchitectureOf(nearest),
            folder,
            root.StateFolder);
    }

    public string? ArchitectureOf(string? fromDefinitionFolder, string? fromKernel) =>
        fromDefinitionFolder ?? fromKernel ?? ConfiguredArchitecture;

    public string? OtherProjectFile() {
        if (ProjectFile is null || !System.IO.File.Exists(File)) {
            return null;
        }
        try {
            return SnapshotText.Read(StateFile.Read(File)).ProjectFile is { } saved
                && !string.Equals(saved, ProjectFile, RelativePath.Comparison)
                ? saved
                : null;
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
            return null;
        }
    }

    static string Relative(string root, string path) => RelativePath.Of(root, path).Replace('\\', '/');
}
