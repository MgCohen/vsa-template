namespace Umpire.Hosts.Web;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;
using Umpire.Kernels;

public class WebHost : AppHost {
    WebApplicationBuilder? builder;
    WebApplication? web;
    AppSignals? signals;
    PosixSignalRegistration? terminate;
    CancellationTokenRegistration stopping;
    Type? root;

    public WebHost() {
    }

    public WebHost(string[] args) : base(args) {
    }

    protected virtual string RoutePattern => "/api/{**" + HttpApi.NameKey + "}";

    public override void Dispose() {
        signals?.Dispose();
        signals = null;
        terminate?.Dispose();
        terminate = null;
        stopping.Dispose();
        if (web is { } running) {
            web = null;
            running.StopAsync().GetAwaiter().GetResult();
            running.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
        base.Dispose();
    }

    protected override IServiceCollection CreateServices() {
        builder = WebApplication.CreateBuilder(Args);
        builder.Services.AddSingleton<IHostLifetime, AppLifetime>();
        return builder.Services;
    }

    protected override void Configure(IServiceCollection services, AppTypes types) {
        base.Configure(services, types);
        root = Views.RootOf(types);
        if (root is not null) {
            services.AddRazorComponents().AddInteractiveServerComponents();
            services.TryAddEnumerable(ServiceDescriptor.Scoped<CircuitHandler, CircuitContext>());
        }
    }

    protected override IServiceProvider BuildProvider(IServiceCollection services) {
        var built = builder
            ?? throw new InvalidOperationException($"{GetType().Name} has no services. Run it with an AppBuilder.");
        web = built.Build();
        builder = null;
        if (OperationSends.NoConverterWarning(web.Services) is { } warning) {
            web.Logger.LogWarning("{Warning}", warning);
        }
        web.Use(async (http, next) => {
            HostWork.MarkCurrentFlow();
            await next(http);
        });
        HttpApi.Map(web, RoutePattern);
        if (root is not null) {
            Views.Map(web, root);
        }
        return web.Services;
    }

    protected override void Start(IServiceProvider services, AppStop stop) {
        web!.StartAsync().GetAwaiter().GetResult();
        stopping = web.Lifetime.ApplicationStopping.Register(() => stop.Request());
        signals = AppSignals.Listen(stop);
        terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context => {
            context.Cancel = true;
            stop.Request();
        });
    }
}
