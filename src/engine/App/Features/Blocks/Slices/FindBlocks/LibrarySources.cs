namespace Blocks.Slices.FindBlocks;

using Facts.Domain.Shared;
using Umpire.Architecture;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;
using Umpire.Config;

static class LibrarySources {
    public static IReadOnlyDictionary<string, ProjectSources> With(
        IReadOnlyDictionary<string, ProjectSources> projects, string bin, string libraryRoot) {
        if (libraryRoot.Length == 0 || !Directory.Exists(bin)) {
            return projects;
        }
        var all = projects.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.GetFiles(bin, "*" + StateLayout.FactsExtension)) {
            var fileName = Path.GetFileName(file);
            var name = fileName.Substring(0, fileName.Length - StateLayout.FactsExtension.Length);
            if (!all.ContainsKey(name) && Read(file, Path.GetFullPath(libraryRoot)) is { } sources) {
                all[name] = sources;
            }
        }
        return all;
    }

    static ProjectSources? Read(string file, string root) {
        try {
            var facts = FactsCache.Read(file);
            var byPath = facts.ByPath();
            var files = facts.Files
                .Where(f => !f.IsGenerated && f.Path.StartsWith(LibraryExport.MappedRoot, StringComparison.Ordinal))
                .Select(f => new LibraryFile(OnDisk(root, f.Path), [.. byPath[f.Path]]))
                .ToList();
            return files.Count == 0 ? null : new ProjectSources(
                [.. files.Select(f => f.Path).Distinct(StringComparer.OrdinalIgnoreCase)],
                [.. files.SelectMany(f => f.Types.Select(t => TypeOf(t, f.Path)))
                    .GroupBy(t => t.FullName, StringComparer.Ordinal).Select(g => g.First())]);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) {
            return null;
        }
    }

    static string OnDisk(string root, string libraryPath) =>
        Path.GetFullPath(Path.Combine(root, libraryPath.Substring(LibraryExport.MappedRoot.Length)));

    static TypeSource TypeOf(FactsEntry type, string file) => new(type.Ref.FullName, new Source(file, 1));

    sealed record LibraryFile(string Path, IReadOnlyList<FactsEntry> Types);
}
