namespace Umpire.Kernels;

using Microsoft.Extensions.DependencyInjection;

public class Kernel {
    public void Install(IServiceCollection services, AppTypes types) => Configure(services, types);

    public void InstallAfterModules(IServiceCollection services, AppTypes types) =>
        ConfigureAfterModules(services, types);

    protected virtual void Configure(IServiceCollection services, AppTypes types) {
    }

    protected virtual void ConfigureAfterModules(IServiceCollection services, AppTypes types) {
    }
}
