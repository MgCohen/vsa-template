namespace Composition.Tests;

using Umpire.Config;
using Umpire.Kernels;
using Umpire.Vsa.Composition;

public sealed class LocalApp<THost>(params Module[] modules) where THost : LocalHost, new() {
    volatile RunApp? running;

    public THost Host { get; private set; } = new();

    public AppState State => running?.State ?? AppState.Stopped;

    public App Start() {
        Host = new THost();
        var services = Host.NewServices();
        new Composer(new VsaKernel(), new AppTypes(new FixedModules([.. modules])), Host.ReadArguments(),
                [new UmpireConfigSettings(UmpireConfig.In(AppContext.BaseDirectory))])
            .Then(new HostStep(Host))
            .Compose(services);
        var app = new RunApp();
        app.Start(Host, Host.NewProvider(services));
        return running = app;
    }

    public void Stop() => running?.Stop();
}
