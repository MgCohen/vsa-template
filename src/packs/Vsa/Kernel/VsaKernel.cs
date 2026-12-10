namespace Umpire.Vsa;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Vsa.Commands;
using Umpire.Vsa.Events;
using Umpire.Vsa.Infrastructure;
using Umpire.Vsa.Requests;
using Umpire.Vsa.Presenters;

public class VsaKernel : Kernel {
    protected override void Configure(IServiceCollection services, AppTypes types) {
        services.AddRequestHandlers();
        services.AddEventHandlers(typeof(Presenter));
        services.AddCommandHandlers();
        services.AddPresenters(types);
        services.AddSingleton(typeof(InMemoryStore<,>));
        services.AddScoped(typeof(IRepository<,>), typeof(InMemoryRepository<,>));
    }
}
