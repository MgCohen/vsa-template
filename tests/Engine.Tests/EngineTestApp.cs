namespace Engine.Tests;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Composition;

sealed class EngineTestApp(params Module[] modules) : App {
    public override Kernel Kernel { get; } = new VsaKernel();

    public static async Task<Result<TResponse>> Publish<TResponse>(
        IMessage<TResponse> message, IEnumerable<Module>? modules = null) {
        using var host = new EngineTestApp([.. modules ?? RunEngineTests.EngineModules()]).Build();
        await using var scope = host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IBus>().Publish(message, default);
    }

    public EngineBuild Build() {
        var host = new EngineTestHost();
        return new EngineBuild(host, HostBuilds.Build(host, this, modules));
    }
}
