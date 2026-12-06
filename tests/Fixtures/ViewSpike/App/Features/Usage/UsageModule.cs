namespace ViewSpike.Features.Usage;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using ViewSpike.Features.Usage.Infrastructure;

public sealed class UsageModule : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton<UsageMeter>();
}
