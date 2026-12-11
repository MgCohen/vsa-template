namespace Composition.Tests.Pipeline.Hooked;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;

public sealed class HookedModule : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton<HookLog>().AddSingleton<MessageHookLog>();
}
