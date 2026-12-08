namespace Blocks.Infrastructure;

using System.Text.Json.Nodes;
using Facts.Infrastructure.Json;
using Umpire.Config;
using Umpire.IO;

// The facts files of one block in State/Facts/: the analyzer wrote them, so they name the projects of the block. A block
// with facts files needs no .csproj (Unity writes only IDE project files). This reads only the project file and the paths, not the whole
// facts. The paths are relative to the folder of the root config. The project folder is the folder of the project file, else the
// common folder of the paths.
public sealed class StateFacts {
    const string DefinitionFolder = "Definition";
    const string ProjectFileKey = "projectFile";
    const string TypesKey = "types";
    const string PathsKey = "paths";

    readonly IReadOnlyList<SavedRoot> saved;

    StateFacts(IReadOnlyList<SavedRoot> saved) => this.saved = saved;

    // The project folders (facts file roots) of the facts files of the block.
    public IReadOnlyList<string> Roots => [.. saved.Select(s => s.Root)];

    public bool HasAny => saved.Count > 0;

    // True if a facts file of the block has its project folder in <block>/Definition/ (P-4: the definition assembly), and
    // the analyzer wrote it after the last change of a source file there. An older facts file is left from a project that is
    // gone or did not compile again, so it does not cover the folder.
    public bool CoversDefinition(string block) {
        var folder = PathText.Full(Path.Combine(block, DefinitionFolder));
        var changed = LastSourceChange(folder);
        return saved.Any(s => PathText.IsAtOrUnder(PathText.Full(s.Root), folder) && s.Written >= changed);
    }

    public static StateFacts Of(string block) {
        try {
            var config = RootConfig.Find(block);
            var layout = config is null ? null : new StateLayout(config.StateFolder, config.StatePaths);
            if (config is null || layout is null || !Directory.Exists(layout.Facts)) {
                return new StateFacts([]);
            }
            var full = PathText.Full(block);
            var roots = new List<SavedRoot>();
            var ignored = RootConfig.IgnoredIn(config.Folder);
            foreach (var file in Directory.GetFiles(layout.Facts, "*" + StateLayout.FactsExtension)) {
                if (RootOf(config.Folder, ignored, file) is not { } folder) {
                    continue;
                }
                var owner = PathText.Full(Path.Combine(config.Folder, RootConfig.BlockOf(config.Folder, folder)));
                if (PathText.Equal(owner, full)) {
                    roots.Add(new SavedRoot(folder, File.GetLastWriteTimeUtc(file)));
                }
            }
            return new StateFacts(roots);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or InvalidOperationException) {
            return new StateFacts([]);
        }
    }

    static string? RootOf(string root, IgnoredFolders ignored, string file) {
        try {
            return SafeFile.Read(file) is { } text ? FolderOf(root, ignored, JsonFiles.Parse(text)) : null;
        } catch (Exception e)
            when (e is IOException or UnauthorizedAccessException or FormatException or InvalidOperationException) {
            return null;
        }
    }

    static string FolderOf(string root, IgnoredFolders ignored, JsonNode facts) =>
        facts[ProjectFileKey]?.GetValue<string>() is { } project
        ? PathText.Full(Path.GetDirectoryName(Path.Combine(root, project)) ?? root)
        : PathText.Full(Path.Combine(root, FactsPaths.FolderOf(ignored, PathsIn(facts))));

    static IEnumerable<string> PathsIn(JsonNode facts) => (facts[TypesKey] as JsonArray ?? new JsonArray())
        .SelectMany(type => type?[PathsKey] as JsonArray ?? new JsonArray())
        .Select(path => path?.GetValue<string>() ?? "");

    static DateTime LastSourceChange(string folder) => !Directory.Exists(folder) ? DateTime.MinValue
        : Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories).Select(File.GetLastWriteTimeUtc)
            .DefaultIfEmpty(DateTime.MinValue).Max();

    sealed record SavedRoot(string Root, DateTime Written);
}
