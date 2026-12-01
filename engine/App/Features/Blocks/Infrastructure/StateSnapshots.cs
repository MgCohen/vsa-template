namespace Blocks.Infrastructure;

using System.Text.RegularExpressions;
using Umpire.Config;

// The snapshots of one block in State/Snapshots/: the analyzer wrote them, so they name the projects of the block. A block
// with snapshots needs no .csproj (Unity writes only IDE project files). This reads only the top fields "block" and "root",
// not the whole snapshot.
public sealed class StateSnapshots {
    const string DefinitionFolder = "Definition";
    static readonly Regex BlockField = new("\"block\"\\s*:\\s*\"(?<value>(?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.Compiled);
    static readonly Regex RootField = new("\"root\"\\s*:\\s*\"(?<value>(?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.Compiled);

    StateSnapshots(IReadOnlyList<string> roots) => Roots = roots;

    // The project folders (snapshot roots) of the snapshots of the block.
    public IReadOnlyList<string> Roots { get; }

    public bool HasAny => Roots.Count > 0;

    // True if a snapshot of the block has its project folder in <block>/Definition/ (P-4: the definition assembly).
    public bool CoversDefinition(string block) {
        var folder = Full(Path.Combine(block, DefinitionFolder));
        return Roots.Any(root => IsAtOrUnder(Full(root), folder));
    }

    public static StateSnapshots Of(string block) {
        try {
            var config = RootConfig.Find(block);
            var layout = config is null ? null : new StateLayout(config.StateFolder);
            if (config is null || layout is null || !Directory.Exists(layout.Snapshots)) {
                return new StateSnapshots([]);
            }
            var full = Full(block);
            var roots = new List<string>();
            foreach (var file in Directory.GetFiles(layout.Snapshots, "*" + StateLayout.SnapshotExtension)) {
                var text = File.ReadAllText(file);
                var relative = Value(BlockField, text);
                var owner = relative is { Length: > 0 } ? Full(Path.Combine(config.Folder, relative)) : Full(config.Folder);
                if (string.Equals(owner, full, StringComparison.OrdinalIgnoreCase)) {
                    roots.Add(Value(RootField, text) is { Length: > 0 } root ? root : full);
                }
            }
            return new StateSnapshots(roots);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
            return new StateSnapshots([]);
        }
    }

    static string? Value(Regex field, string text) =>
        field.Match(text) is { Success: true } match ? Regex.Unescape(match.Groups["value"].Value) : null;

    static string Full(string path) =>
        Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    static bool IsAtOrUnder(string path, string folder) =>
        string.Equals(path, folder, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}
