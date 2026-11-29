namespace Umpire.Kernels;

using Microsoft.Extensions.DependencyInjection;

public sealed class LocalSession : IDisposable {
    readonly IServiceScope scope;

    internal LocalSession(LocalHost host, IServiceScope scope) {
        Host = host;
        this.scope = scope;
    }

    public IServiceProvider Services => scope.ServiceProvider;

    internal LocalHost Host { get; }

    public void Dispose() => scope.Dispose();
}
