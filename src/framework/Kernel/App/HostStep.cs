namespace Umpire.Kernels;

using Microsoft.Extensions.DependencyInjection;

sealed class HostStep(AppHost host) : ICompositionStep {
    public void Apply(IServiceCollection services, AppTypes types) => host.ConfigureHost(services, types);
}
