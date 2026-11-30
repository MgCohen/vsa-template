namespace Umpire.Kernels;

using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Config;

public sealed class AppBuilder<TApp> where TApp : App {
    readonly AppHost host;
    readonly List<ICompositionStep> steps = [];
    IModuleProvider modules = new ScannedModules();
    ISettingsProvider[] settings = [];
    Func<TApp> create = Create;
    int ran;

    AppBuilder(AppHost host) {
        this.host = host;
    }

    public static AppBuilder<TApp> WithHost(AppHost host) {
        if (host is null) {
            throw new ArgumentNullException(nameof(host));
        }
        host.Claim();
        return new AppBuilder<TApp>(host);
    }

    public AppBuilder<TApp> WithModules(IModuleProvider provider) {
        modules = provider ?? throw new ArgumentNullException(nameof(provider));
        return this;
    }

    public AppBuilder<TApp> WithSettings(params ISettingsProvider[] providers) {
        if (providers is null || providers.Any(provider => provider is null)) {
            throw new ArgumentNullException(nameof(providers));
        }
        settings = providers;
        return this;
    }

    public AppBuilder<TApp> WithServices(Action<IServiceCollection> configure) {
        if (configure is null) {
            throw new ArgumentNullException(nameof(configure));
        }
        return WithStep(new ServicesStep((services, _) => configure(services)));
    }

    public AppBuilder<TApp> WithServices(Action<IServiceCollection, AppTypes> configure) =>
        WithStep(new ServicesStep(configure ?? throw new ArgumentNullException(nameof(configure))));

    public AppBuilder<TApp> WithStep(ICompositionStep step) {
        steps.Add(step ?? throw new ArgumentNullException(nameof(step)));
        return this;
    }

    public AppBuilder<TApp> WithApp(Func<TApp> factory) {
        create = factory ?? throw new ArgumentNullException(nameof(factory));
        return this;
    }

    public TApp Run() {
        if (Interlocked.Exchange(ref ran, 1) == 1) {
            throw new InvalidOperationException(
                $"This AppBuilder already ran {typeof(TApp).Name}. Make a new AppBuilder for the next run.");
        }
        TApp app;
        IServiceProvider provider;
        try {
            app = create() ?? throw new InvalidOperationException(
                $"The factory of WithApp gave no {typeof(TApp).Name}. Return a new app from it.");
            var types = new AppTypes(modules, app.GetType().Assembly);
            var services = host.NewServices();
            new Composer(app.Kernel, types, host.ReadArguments(), SettingsOrDefault())
                .Then(new HostStep(host))
                .Then(steps)
                .Compose(services);
            provider = host.NewProvider(services);
        } catch {
            host.Dispose();
            throw;
        }
        app.Start(host, provider);
        return app;
    }

    static TApp Create() {
        var type = typeof(TApp);
        var constructor = type.IsAbstract ? null : type.GetConstructor(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
        if (constructor is null) {
            throw new InvalidOperationException(
                $"{type.Name} has no constructor with no parameters. "
                + $"Give one with WithApp(() => new {type.Name}(...)).");
        }
        try {
            return (TApp)constructor.Invoke(null);
        } catch (TargetInvocationException e) when (e.InnerException is { } inner) {
            ExceptionDispatchInfo.Capture(inner).Throw();
            throw;
        }
    }

    IReadOnlyList<ISettingsProvider> SettingsOrDefault() =>
        settings.Length > 0 ? settings : [new UmpireConfigSettings(UmpireConfig.In(AppContext.BaseDirectory))];
}
