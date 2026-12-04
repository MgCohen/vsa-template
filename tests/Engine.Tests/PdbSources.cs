namespace Engine.Tests;

using System.Collections.Concurrent;
using Facts.Domain.Shared;
using Facts.Infrastructure;
using Umpire.Architecture;

static class PdbSources {
    static readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, string>> pdbFiles =
        new(StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyDictionary<string, ProjectSources> Of(string bin, ReadOptions? options = null) {
        var found = new Dictionary<string, ProjectSources>(StringComparer.OrdinalIgnoreCase);
        foreach (var dll in BinReader.ReferencesFirst(bin, options?.References ?? [])) {
            try {
                using var symbols = new SymbolReader(WithPdb(bin, dll), options?.SourceRoot);
                if (symbols.HasSymbols) {
                    var sources = new ProjectSources(symbols.Documents(), [.. symbols.TypeSources()]);
                    found.TryAdd(Path.GetFileNameWithoutExtension(dll), sources);
                }
            } catch (Exception e) when (e is BadImageFormatException or IOException or InvalidOperationException) {
                continue;
            }
        }
        return found;
    }

    public static IReadOnlyDictionary<string, Source> Sources(IEnumerable<string> files, string? sourceRoot = null) {
        var sources = new Dictionary<string, Source>();
        foreach (var file in files) {
            using var symbols = new SymbolReader(file, sourceRoot);
            foreach (var type in symbols.TypeSources()) {
                sources.TryAdd(type.FullName, type.Source);
            }
        }
        return sources;
    }

    public static ReadOptions Options(string bin, ReadOptions? options = null) {
        var given = options ?? ReadOptions.None;
        var projects = new Dictionary<string, ProjectSources>(StringComparer.OrdinalIgnoreCase);
        foreach (var project in Of(bin, given).Concat(given.Projects)) {
            projects[project.Key] = project.Value;
        }
        return given with { Projects = projects };
    }

    public static BinReader Reader(string bin, ReadOptions? options = null) => new(bin, Options(bin, options));

    static string WithPdb(string bin, string dll) {
        var folder = Path.GetFileName(Path.GetDirectoryName(dll));
        if (File.Exists(Path.ChangeExtension(dll, ".pdb"))
            || !string.Equals(folder, BinReader.DefinitionsName, StringComparison.OrdinalIgnoreCase)) {
            return dll;
        }
        var outputs = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(bin)));
        var pdbs = outputs is null ? null : pdbFiles.GetOrAdd(outputs, Index);
        return pdbs is not null && pdbs.TryGetValue(Path.GetFileNameWithoutExtension(dll), out var pdb)
            ? Path.ChangeExtension(pdb, ".dll")
            : dll;
    }

    static IReadOnlyDictionary<string, string> Index(string outputs) {
        var found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(outputs)) {
            return found;
        }
        foreach (var pdb in Directory.EnumerateFiles(outputs, "*.pdb", SearchOption.AllDirectories)) {
            if (File.Exists(Path.ChangeExtension(pdb, ".dll"))) {
                found.TryAdd(Path.GetFileNameWithoutExtension(pdb), pdb);
            }
        }
        return found;
    }
}
