namespace Engine.Tests;

using Facts.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;

sealed class PdbSourcesModule : Module {
    protected override void Configure(IServiceCollection services) =>
        services.AddSingleton<IFactSource<BinQuery, BinFacts>, PdbBinSource>();
}
