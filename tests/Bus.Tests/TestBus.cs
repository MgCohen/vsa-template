namespace Bus.Tests;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class TestBus : IAsyncDisposable {
    readonly BusApp app;
    readonly BusHost host;

    TestBus(BusApp app, BusHost host) {
        this.app = app;
        this.host = host;
    }

    public IBus Bus => host.Bus;

    public IReadOnlyList<string> Lines => host.Lines.All;

    public IServiceProvider Services => host.Services;

    public static TestBus Start(Module module, params PipelineBuilder[] pipelines) => Start([module], pipelines);

    public static TestBus Start(IReadOnlyList<Module> modules, params PipelineBuilder[] pipelines) =>
        Start(modules, _ => { }, pipelines);

    public static TestBus Start(IReadOnlyList<Module> modules, Action<IServiceCollection> more, params PipelineBuilder[] pipelines) {
        var host = new BusHost();
        var app = AppBuilder<BusApp>.WithHost(host)
            .WithModules(new FixedModules([.. modules]))
            .WithSettings(new NoSettings())
            .WithServices(services => {
                Add(services, pipelines);
                more(services);
            })
            .Run();
        return new TestBus(app, host);
    }

    public Task<Result> Publish(IMessage message) => Bus.Publish(message);

    public Task<Result<TResponse>> Publish<TResponse>(IMessage<TResponse> message) => Bus.Publish(message);

    public ValueTask DisposeAsync() => app.DisposeAsync();

    static void Add(IServiceCollection services, PipelineBuilder[] pipelines) {
        services.AddSingleton<Lines>();
        foreach (var pipeline in pipelines) {
            services.AddPipeline(pipeline);
        }
    }
}

public sealed class BusApp : App<Kernel>;
