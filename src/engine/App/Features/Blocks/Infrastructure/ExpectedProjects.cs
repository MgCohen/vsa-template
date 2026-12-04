namespace Blocks.Infrastructure;

using System.Text.Json;
using System.Text.Json.Nodes;
using Facts.Domain.Shared;
using Umpire.Config;
using Umpire.Utility;

public static class ExpectedProjects {
    const string ProjectPattern = "*.csproj";
    const string AssemblyPattern = "*.asmdef";
    const string NameField = "name";
    const string IgnoredFoldersKey = "umpire.check.ignored_folders";
    static readonly string[] Defaults = ["Library", "Packages"];
    static readonly char[] Separators = [',', ';'];

    public static IReadOnlyList<string> Of(
        string block, IReadOnlyList<string> innerFolders, IReadOnlyList<string> ignoredFolders,
        IReadOnlyDictionary<string, ProjectSources> facts) {
        IReadOnlyList<string> ignored = [.. ignoredFolders, .. Configured(block), .. Defaults];
        var folders = EntryFiles.SourceFolders(block)
            .Where(folder => !innerFolders.Any(inner => IsAtOrUnder(folder, inner)))
            .Where(folder => !IsAtOrUnder(folder, Path.Combine(block, DefinitionType.FolderName)))
            .Where(folder => !ReadOptions.IsIgnored(RelativePath.Of(block, folder) + "/", ignored))
            .ToList();
        var assemblies = folders.SelectMany(folder => Directory.GetFiles(folder, AssemblyPattern)).ToList();
        var names = assemblies.Count > 0
            ? assemblies.Select(AssemblyName).OfType<string>()
            : folders.SelectMany(folder => Directory.GetFiles(folder, ProjectPattern))
                .Select(file => ProjectName(file, facts));
        return [.. names.Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];
    }

    static IEnumerable<string> Configured(string block) =>
        (UmpireConfig.In(block).Value(IgnoredFoldersKey) ?? "").Split(Separators)
            .Select(item => item.Trim().Trim('/', '\\')).Where(item => item.Length > 0);

    static string ProjectName(string file, IReadOnlyDictionary<string, ProjectSources> facts) =>
        facts.FirstOrDefault(project => project.Value.ProjectFile is { } given && IsSame(given, file)).Key
        ?? Path.GetFileNameWithoutExtension(file);

    static string? AssemblyName(string file) {
        try {
            return JsonNode.Parse(File.ReadAllText(file)) is JsonObject json && json[NameField] is JsonValue value
                && value.TryGetValue<string>(out var name) && name.Length > 0
                ? name
                : Path.GetFileNameWithoutExtension(file);
        } catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) {
            return Path.GetFileNameWithoutExtension(file);
        }
    }

    static bool IsSame(string one, string other) =>
        string.Equals(Path.GetFullPath(one), Path.GetFullPath(other), StringComparison.OrdinalIgnoreCase);

    static bool IsAtOrUnder(string path, string folder) =>
        string.Equals(path, folder, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}
