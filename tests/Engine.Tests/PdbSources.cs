namespace Engine.Tests;

using Facts.Domain.Shared;
using Facts.Infrastructure;
using Umpire.Architecture;

static class PdbSources {
    public static IReadOnlyDictionary<string, ProjectSources> Of(string bin, ReadOptions? options = null) {
        var found = new Dictionary<string, ProjectSources>(StringComparer.OrdinalIgnoreCase);
        foreach (var dll in BinReader.ReferencesFirst(bin, options?.References ?? [], options?.Definitions ?? [])) {
            try {
                using var symbols = new SymbolReader(dll);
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

    public static IReadOnlyDictionary<string, Source> Sources(IEnumerable<string> files) {
        var sources = new Dictionary<string, Source>();
        foreach (var file in files) {
            using var symbols = new SymbolReader(file);
            foreach (var type in symbols.TypeSources()) {
                sources.TryAdd(type.FullName, type.Source);
            }
        }
        return sources;
    }

    public static ReadOptions Options(string bin, ReadOptions? options = null) =>
        With(Of(bin, options), options ?? ReadOptions.None);

    public static ReadOptions With(IReadOnlyDictionary<string, ProjectSources> symbols, ReadOptions given) {
        var projects = new Dictionary<string, ProjectSources>(StringComparer.OrdinalIgnoreCase);
        foreach (var project in symbols.Concat(given.Projects)) {
            projects[project.Key] = project.Value;
        }
        return given with { Projects = projects };
    }

    public static BinReader Reader(string bin, ReadOptions? options = null) => new(bin, Options(bin, options));
}
