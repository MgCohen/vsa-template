namespace Facts;

using Facts.Infrastructure;
using Facts.Infrastructure.Json;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Architecture;
using Umpire.Vsa.Composition;

public sealed class FactsPlugin : Plugin {
    protected override void Configure(IServiceCollection services) {
        services.AddSingleton<IFactSource<BinQuery, BinFacts>, BinSource>();
        services.AddSingleton<IFactSource<BlockFolderQuery, BlockFolders>, BlockFolderSource>();
        services.AddSingleton(_ => TagTypes.Scan(JsonFiles.TagAssemblies));
        services.AddSingleton(provider => new JsonFiles(JsonFiles.ConvertersOf(provider.GetRequiredService<TagTypes>())));
    }
}
