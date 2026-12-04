namespace Engine.Tests;

using Facts.Infrastructure;

sealed class PdbBinSource : IFactSource<BinQuery, BinFacts> {
    public BinFacts Read(BinQuery query) =>
        new BinSource().Read(query with { Options = PdbSources.Options(query.Bin, query.Options) });
}
