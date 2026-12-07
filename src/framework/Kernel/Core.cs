namespace Umpire.Kernels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Umpire.Config;
using Umpire.Messages.Handlers;
using Umpire.Serialization;

sealed class Core(HostArguments arguments) : Kernel {
    protected override void Configure(IServiceCollection services, AppTypes types) {
        services.TryAddSingleton(arguments);
        services.AddSingleton(types);
        services.TryAddSingleton<AppStop>();
        services.TryAddSingleton(_ => MessageChecks.From(UmpireConfig.In(AppContext.BaseDirectory)));
        services.AddBus();
        services.AddSerializer(types);
        AutoRegistration.Add(services, types);
    }
}
