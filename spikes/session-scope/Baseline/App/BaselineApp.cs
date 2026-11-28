namespace Baseline;

using Baseline.Components;

public sealed class BaselineApp {
    public async Task Run(string[] args) {
        var builder = WebApplication.CreateBuilder(args);
        Compose(builder.Services);
        builder.Services.AddRazorComponents().AddInteractiveServerComponents();
        var web = builder.Build();
        web.UseAntiforgery();
        web.MapStaticAssets();
        web.MapRazorComponents<Root>().AddInteractiveServerRenderMode();
        await web.RunAsync();
    }

    static void Compose(IServiceCollection services) {
        services.AddScoped<Bus>();
        services.AddSingleton<OperationOut>();
        services.AddScoped<IRequestHandler<Ping, PingResponse>, PingHandler>();
        services.AddScoped<PingPresenter>();
        services.AddScoped<IEventHandler<Ponged>>(s => s.GetRequiredService<PingPresenter>());
        services.AddScoped<FooTally>();
        services.AddScoped(typeof(IEventHandler<>), typeof(Foo<>));
        services.AddScoped(typeof(IEventHandler<>), typeof(OutHandler<>));
    }
}
