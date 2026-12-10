namespace Composition.Tests.Alpha;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Composition.Tests.Zeta;

public sealed class AlphaModule : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton<Report>();
}

public sealed class Report(Tool tool) {
    public Tool Tool { get; } = tool;
}
