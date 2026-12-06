namespace Blocks.Infrastructure;

using System.Text.RegularExpressions;
using Umpire.Config;

// The facts files of one block in State/Facts/: the analyzer wrote them, so they name the projects of the block. A block
// with facts files needs no .csproj (Unity writes only IDE project files). This reads only the project file and the paths, not the whole
// facts. The paths are relative to the folder of the root config. The project folder is the folder of the project file, else the
// common folder of the paths.
public sealed class StateFacts {
    const string DefinitionFolder = "Definition";
    static readonly Regex ProjectFileField = new(@"""projectFile""\s*:\s*""(?<value>(?:[^""\\]|\\.)*)""", RegexOptions.Compiled);
    static readonly Regex PathsField = new(@"""paths""\s*:\s*\[(?<list>[^\]]*)\]", RegexOptions.Compiled);
    static readonly Regex Text = new(@"""(?<value>(?:[^""\\]|\\.)*)""", RegexOptions.Compiled);

    readonly IReadOnlyList<SavedRoot> saved;

    StateFacts(IReadOnlyList<SavedRoot> saved) => this.saved = saved;

    // The project folders (facts file roots) of the facts files of the block.
    public IReadOnlyList<string> Roots => [.. saved.Select(s => s.Root)];

    public bool HasAny => saved.Count > 0;

    // True if a facts file of the block has its project folder in <block>/Definition/ (P-4: the definition assembly), and
    // the analyzer wrote it after the last change of a source file there. An older facts file is left from a project that is
    // gone or did not compile again, so it does not cover the folder.
    public bool CoversDefinition(string block) {
        var folder = Full(Path.Combine(block, DefinitionFolder));
        var changed = LastSourceChange(folder);
        return saved.Any(s => IsAtOrUnder(Full(s.Root), folder) && s.Written >= changed);
    }

    public static StateFacts Of(string block) {
        try {
            var config = RootConfig.Find(block);
            var layout = config is null ? null : new StateLayout(config.StateFolder, config.Paths);
            if (config is null || layout is null || !Directory.Exists(layout.Facts)) {
                return new StateFacts([]);
            }
            var full = Full(block);
            var roots = new List<SavedRoot>();
            foreach (var file in Directory.GetFiles(layout.Facts, "*" + StateLayout.FactsExtension)) {
                var text = File.ReadAllText(file);
                var folder = FolderOf(config.Folder, text);
                var owner = Full(Path.Combine(config.Folder, RootConfig.BlockOf(config.Folder, folder)));
                if (string.Equals(owner, full, StringComparison.OrdinalIgnoreCase)) {
                    roots.Add(new SavedRoot(folder, File.GetLastWriteTimeUtc(file)));
                }
            }
            return new StateFacts(roots);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
            return new StateFacts([]);
        }
    }

    static string FolderOf(string root, string text) => ProjectFileField.Match(text) is { Success: true } project
        ? Full(Path.GetDirectoryName(Path.Combine(root, Regex.Unescape(project.Groups["value"].Value))) ?? root)
        : Full(Path.Combine(root, FactsPaths.FolderOf(PathsIn(text))));

    static IEnumerable<string> PathsIn(string text) => PathsField.Matches(text).Cast<Match>()
        .SelectMany(list => Text.Matches(list.Groups["list"].Value).Cast<Match>())
        .Select(path => Regex.Unescape(path.Groups["value"].Value));

    static DateTime LastSourceChange(string folder) => !Directory.Exists(folder) ? DateTime.MinValue
        : Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories).Select(File.GetLastWriteTimeUtc)
            .DefaultIfEmpty(DateTime.MinValue).Max();

    static string Full(string path) =>
        Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    static bool IsAtOrUnder(string path, string folder) =>
        string.Equals(path, folder, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    sealed record SavedRoot(string Root, DateTime Written);
}
