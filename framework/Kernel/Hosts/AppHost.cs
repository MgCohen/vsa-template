namespace Umpire.Kernels;

using Microsoft.Extensions.DependencyInjection;

public class AppHost : IDisposable {
    ServiceProvider? provider;
    int claimed;

    public AppHost() : this([]) {
    }

    public AppHost(string[] args) {
        Args = args ?? throw new ArgumentNullException(nameof(args));
    }

    protected string[] Args { get; set; }

    public virtual void Dispose() {
        provider?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        provider = null;
        GC.SuppressFinalize(this);
    }

    internal HostArguments ReadArguments() => Arguments(Args);

    internal IServiceCollection NewServices() => CreateServices();

    internal void ConfigureHost(IServiceCollection services, AppTypes types) => Configure(services, types);

    internal IServiceProvider NewProvider(IServiceCollection services) => BuildProvider(services);

    internal void StartHost(IServiceProvider services, AppStop stop) => Start(services, stop);

    internal void Claim() {
        if (Interlocked.Exchange(ref claimed, 1) == 1) {
            throw new InvalidOperationException(
                $"{GetType().Name} is for one app only. Give a new host to each AppBuilder.");
        }
    }

    protected virtual IServiceCollection CreateServices() => new ServiceCollection();

    protected virtual void Configure(IServiceCollection services, AppTypes types) {
    }

    protected virtual IServiceProvider BuildProvider(IServiceCollection services) {
        provider = services.BuildServiceProvider();
        DiEngine.UseReflectionIfInterpreted(provider);
        return provider;
    }

    protected virtual void Start(IServiceProvider services, AppStop stop) {
    }

    protected virtual HostArguments Arguments(string[] args) => HostArguments.Read(args);
}
