namespace ViewSpike.Features.Settings;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using ViewSpike.Features.Settings.Infrastructure;

public sealed class SettingsModule : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton<SettingsStore>();
}
