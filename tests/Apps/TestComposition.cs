namespace Tests.Apps;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Config;
using Umpire.Kernels;

public static class TestComposition {
    public static IServiceCollection Compose(
        IServiceCollection services, AppHost host, Kernel kernel, AppTypes types, HostArguments arguments) {
        new Composer(kernel, types, arguments, [new UmpireConfigSettings(UmpireConfig.In(AppContext.BaseDirectory))])
            .Then(new HostStep(host))
            .Compose(services);
        return services;
    }

    public static IServiceProvider Provider(AppHost host, Kernel kernel, AppTypes types) =>
        host.NewProvider(Compose(host.NewServices(), host, kernel, types, host.ReadArguments()));
}
