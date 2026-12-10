namespace Composition.Tests.Gadgets;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Vsa.Domain;
using Umpire.Vsa.Infrastructure;

public sealed class Gadget : Entity<int> {
    public Gadget(int id) => Id = id;
}

public sealed class GadgetRepository() : InMemoryRepository<Gadget, int>(new InMemoryStore<Gadget, int>());

public sealed class GadgetCounter(IRepository<Gadget, int> repository) {
    public IRepository<Gadget, int> Repository { get; } = repository;
}

public sealed class GadgetModule : Module {
    protected override void Configure(IServiceCollection services) =>
        services.AddScoped<IRepository<Gadget, int>, GadgetRepository>();
}

public sealed class GadgetCounterModule : Module {
    protected override void Configure(IServiceCollection services) => services.AddScoped<GadgetCounter>();
}
