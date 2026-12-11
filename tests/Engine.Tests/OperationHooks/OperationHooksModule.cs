namespace Engine.Tests.OperationHooks;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;

public sealed class OperationHooksModule(HookCalls calls) : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton(calls);
}
