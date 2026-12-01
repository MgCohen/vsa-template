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
        if (!SnapshotScope.UsesUmpire(project) || SnapshotScope.Any(SnapshotScope.IgnoredFolders(folder), model.SourceFolders)) {
            return null;
        }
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

// P-6: the analyzer writes a snapshot only for a compilation that is or references an Umpire assembly, and only if no source
// folder is in an ignored folder of the block (umpire.check.ignored_folders, and Library/ and Packages/ of Unity). The
// notCompiled list of a snapshot also leaves out the files in the ignored folders.
public static class SnapshotScope {
    const string UmpireAssembly = "Umpire";
    const string IgnoredFoldersKey = "umpire.check.ignored_folders";
    static readonly string[] Defaults = ["Library", "Packages"];
    static readonly char[] Separators = [',', ';'];

    public static bool UsesUmpire(CompileProject project) => IsUmpire(project.Name) || project.References.Any(IsUmpire);

    // The full paths of the ignored folders of a block, relative to the block folder.
    public static IReadOnlyList<string> IgnoredFolders(string block) {
        var configured = UmpireConfig.In(block).Value(IgnoredFoldersKey) ?? "";
        return [.. configured.Split(Separators).Select(item => item.Trim().Trim('/', '\\')).Where(item => item.Length > 0)
            .Concat(Defaults).Select(item => BlockPath.Full(Path.Combine(block, item))).Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    public static bool Any(IReadOnlyList<string> ignored, IEnumerable<string> paths) => paths.Any(path => IsIgnored(ignored, path));

    public static bool IsIgnored(IReadOnlyList<string> ignored, string path) {
        var full = BlockPath.Full(path);
        return ignored.Any(folder => string.Equals(full, folder, RelativePath.Comparison) || BlockPath.IsUnder(folder, full));
    }

    static bool IsUmpire(string name) =>
        name == UmpireAssembly || name.StartsWith(UmpireAssembly + ".", StringComparison.Ordinal);
}
