namespace Framework.Tests.Host;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Config;
using Umpire.Kernels;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Composition;

sealed class WebTestApp : App {
    readonly List<Action<IServiceCollection>> configure = [];
    readonly Module[] modules;

    public WebTestApp(params Module[] modules) => this.modules = modules;

    public override Kernel Kernel { get; } = new VsaKernel();

    public WebTestApp With(Action<IServiceCollection> services) {
        configure.Add(services);
        return this;
    }

    public WebRun Build(params string[] args) {
        var host = CreateHost(args);
        IServiceProvider services;
        try {
            services = Provider(host);
            MessageStart.Check(services);
        } catch {
            host.Dispose();
            throw;
        }
        host.StartHost(services, services.GetRequiredService<AppStop>());
        return new WebRun(host, services);
    }

    public Task<WebRun> Start() => Task.FromResult(Build());

    public App RunOnTestServer() {
        var host = CreateHost([]);
        IServiceProvider services;
        try {
            services = Provider(host);
        } catch {
            host.Dispose();
            throw;
        }
        Start(host, services);
        return this;
    }

    public int RunToEnd() => RunOnTestServer().Completion.GetAwaiter().GetResult();

    public IServiceCollection Registrations() {
        IServiceCollection? registrations = null;
        using (With(services => registrations = services).Build()) {
        }
        return registrations!;
    }

    WebTestHost CreateHost(string[] args) {
        var host = new WebTestHost(args);
        host.Actions.AddRange(configure);
        return host;
    }

    IServiceProvider Provider(WebTestHost host) {
        var services = host.NewServices();
        new Composer(Kernel, new AppTypes(new FixedModules(modules)), host.ReadArguments(),
                [new UmpireConfigSettings(UmpireConfig.In(AppContext.BaseDirectory))])
            .Then(new HostStep(host))
            .Compose(services);
        return host.NewProvider(services);
    }
}
