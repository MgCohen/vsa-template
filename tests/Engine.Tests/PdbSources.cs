namespace Engine.Tests;

using Facts.Domain.Shared;
using Facts.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Architecture;
using Umpire.Kernels;

static class PdbSources {
    public static IReadOnlyDictionary<string, ProjectSources> Of(string bin, ReadOptions? options = null) {
        var found = new Dictionary<string, ProjectSources>(StringComparer.OrdinalIgnoreCase);
        foreach (var dll in BinReader.ReferencesFirst(bin, options?.References ?? [])) {
            try {
                using var symbols = new SymbolReader(WithPdb(bin, dll), options?.SourceRoot);
                if (symbols.HasSymbols) {
                    found.TryAdd(Path.GetFileNameWithoutExtension(dll), new ProjectSources(symbols.Documents(), [.. symbols.TypeSources()]));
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

    static string WithPdb(string bin, string dll) {
        var copy = Path.Combine(bin, Path.GetFileName(dll));
        return File.Exists(Path.ChangeExtension(dll, ".pdb")) || !File.Exists(Path.ChangeExtension(copy, ".pdb")) ? dll : copy;
    }

    public static ReadOptions Options(string bin, ReadOptions? options = null) {
        var given = options ?? ReadOptions.None;
        var projects = new Dictionary<string, ProjectSources>(Of(bin, given).ToDictionary(p => p.Key, p => p.Value), StringComparer.OrdinalIgnoreCase);
        foreach (var project in given.Projects) {
            projects[project.Key] = project.Value;
        }
        return given with { Projects = projects };
    }

    public static BinReader Reader(string bin, ReadOptions? options = null) => new(bin, Options(bin, options));
}

sealed class PdbBinSource : IFactSource<BinQuery, BinFacts> {
    public BinFacts Read(BinQuery query) => new BinSource().Read(query with { Options = PdbSources.Options(query.Bin, query.Options) });
}

sealed class PdbSourcesModule : Module {
    protected override void Configure(IServiceCollection services) =>
        services.AddSingleton<IFactSource<BinQuery, BinFacts>, PdbBinSource>();
}
