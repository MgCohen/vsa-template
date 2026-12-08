using Tests.Apps;

namespace Composition.Tests;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Composition;

public class TestApp<THost>(params Module[] modules) where THost : AppHost, ITestHost, new() {
    readonly List<Action<IServiceCollection>> configure = [];
    volatile RunApp? running;

    public Kernel Kernel { get; } = new VsaKernel();

    public AppState State => running?.State ?? AppState.Stopped;

    public App? Running => running;

    public TestApp<THost> With(Action<IServiceCollection> services) {
        configure.Add(services);
        return this;
    }

    public THost CreateHost(params string[] args) {
        var host = new THost { Line = args };
        host.Actions.AddRange(configure);
        return host;
    }

    public App Start(params string[] args) {
        var build = Composed(args);
        var app = new RunApp();
        app.Start(build.Host, build.Services);
        return running = app;
    }

    public int RunToEnd(params string[] args) => Start(args).Completion.GetAwaiter().GetResult();

    public void Stop() => running?.Stop();

    public TestBuild Build(params string[] args) {
        var build = Composed(args);
        try {
            MessageStart.Check(build.Services);
        } catch {
            build.Dispose();
            throw;
        }
        return build;
    }

    TestBuild Composed(string[] args) {
        var host = CreateHost(args);
        try {
            return new TestBuild(host, TestComposition.Provider(host, Kernel, Types()));
        } catch {
            host.Dispose();
            throw;
        }
    }

    public IServiceCollection Compose(IServiceCollection services, HostArguments? arguments = null) =>
        TestComposition.Compose(services, CreateHost(), Kernel, Types(), arguments ?? HostArguments.Empty);

    AppTypes Types() => new(new FixedModules([.. modules]));
}
