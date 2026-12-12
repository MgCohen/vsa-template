namespace Engine.Tests.LocalRunBus;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Handlers;

public sealed class LocalRunBusModule : Module {
    protected override void Configure(IServiceCollection services) => services.StopOnThrow(ThrowStop.LocalRun);
}
