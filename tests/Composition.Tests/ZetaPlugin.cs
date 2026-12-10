namespace Composition.Tests.Zeta;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;

public sealed class ZetaPlugin : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton<Tool>();
}

public sealed class Tool;
