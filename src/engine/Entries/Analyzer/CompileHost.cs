namespace UmpireEngine;

using Blocks;
using Build;
using Changes;
using CodeCheck;
using Facts;
using Facts.Infrastructure;
using Jobs;
using LoadApp;
using Microsoft.Extensions.DependencyInjection;
using Model;
using Operations;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Versions;

public sealed class CompileHost : AppHost {
    IServiceProvider? services;

    public static Module[] Modules() => [
        new BlocksModule(), new BuildModule(), new ChangesModule(), new CodeCheckModule(), new JobsModule(), new LoadAppModule(),
        new ModelModule(), new VersionsModule(), new FactsPlugin(), new OperationsPlugin(),
    ];

    public Result<TResponse> Send<TResponse>(IMessage<TResponse> message) =>
        SendAsync(message, CancellationToken.None).GetAwaiter().GetResult();

    public async Task<Result<TResponse>> SendAsync<TResponse>(IMessage<TResponse> message, CancellationToken ct) {
        var provider = Volatile.Read(ref services) ?? throw new InvalidOperationException(
            $"{nameof(CompileHost)} does not run. Run the app with this host before a send.");
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IBus>().Publish(message, ct).ConfigureAwait(false);
    }

    public override void Dispose() {
        Volatile.Write(ref services, null);
        base.Dispose();
    }

    protected override void Configure(IServiceCollection services, AppTypes types) {
        base.Configure(services, types);
        services.AddSingleton<IFactSource<PackQuery, bool>, PackSource>();
        services.AddSingleton<IFactSource<ModelQuery, IModelFacts>, ModelSource>();
    }

    protected override void Start(IServiceProvider services, AppStop stop) =>
        Volatile.Write(ref this.services, services);
}
