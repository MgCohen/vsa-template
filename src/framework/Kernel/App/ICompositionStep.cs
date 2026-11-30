namespace Umpire.Kernels;

using Microsoft.Extensions.DependencyInjection;

public interface ICompositionStep {
    void Apply(IServiceCollection services, AppTypes types);
}
