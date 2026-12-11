namespace Engine.Tests.OperationHooks;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;

public sealed class OperationHooksModule : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton<HookCalls>();
}
