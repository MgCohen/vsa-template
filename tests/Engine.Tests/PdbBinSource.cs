namespace Engine.Tests;

using Facts.Domain.Shared;
using Facts.Infrastructure;

sealed class PdbBinSource : IFactSource<BinQuery, BinFacts> {
    static readonly Dictionary<string, IReadOnlyDictionary<string, ProjectSources>> read = new(StringComparer.Ordinal);

    public BinFacts Read(BinQuery query) =>
        new BinSource().Read(query with {
            Options = PdbSources.With(SourcesOf(query.Bin, query.Options), query.Options),
        });

    public IReadOnlyDictionary<string, ProjectSources> SourcesOf(string bin, ReadOptions options) {
        var key = KeyOf(bin, options);
        lock (read) {
            if (!read.TryGetValue(key, out var sources)) {
                sources = PdbSources.Of(bin, options);
                read[key] = sources;
            }
            return sources;
        }
    }

    static string KeyOf(string bin, ReadOptions options) =>
        string.Join("|", BinReader.ReferencesFirst(bin, options.References, options.Definitions)
            .SelectMany(dll => new[] { dll, Path.ChangeExtension(dll, ".pdb") })
            .Select(FileStamp));

    static string FileStamp(string file) {
        var info = new FileInfo(file);
        return info.Exists ? $"{info.FullName}*{info.LastWriteTimeUtc.Ticks}*{info.Length}" : $"{info.FullName}*none";
    }
}
