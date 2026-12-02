namespace Umpire.Kernels;

using Microsoft.Extensions.DependencyInjection;

sealed class ServicesStep(Action<IServiceCollection, AppTypes> configure) : ICompositionStep {
    public void Apply(IServiceCollection services, AppTypes types) => configure(services, types);
}
