namespace Facts;

using System.Text.Json.Serialization;
using Facts.Infrastructure;
using Facts.Infrastructure.Json;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Architecture;
using Umpire.Utility;
using Umpire.Vsa.Composition;

public sealed class FactsPlugin : Plugin {
    protected override void Configure(IServiceCollection services) {
        services.AddSingleton<IFactSource<BinQuery, BinFacts>, BinSource>();
        services.AddSingleton<IFactSource<BlockFolderQuery, BlockFolders>, BlockFolderSource>();
        services.AddSingleton<JsonFiles>();
        services.AddSingleton<JsonConverter, RecordTagConverter>();
        services.AddSingleton<JsonConverter, TagSetConverter>();
        services.AddSingleton(_ => TagTypes.Scan([typeof(ITag).Assembly, typeof(FactsPlugin).Assembly]));
        foreach (var converter in LoadedTypes.Of(typeof(TextConverter<>).Assembly).Where(IsTextConverter)) {
            services.AddSingleton(typeof(JsonConverter), converter);
        }
    }

    static bool IsTextConverter(Type type) =>
        !type.IsAbstract && type.BaseType is { IsGenericType: true } given
        && given.GetGenericTypeDefinition() == typeof(TextConverter<>);
}
