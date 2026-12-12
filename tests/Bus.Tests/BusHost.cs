namespace Bus.Tests;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;

public sealed class BusHost : LocalHost {
    public IBus Bus => Scope.GetRequiredService<IBus>();

    public Lines Lines => Scope.GetRequiredService<Lines>();

    public IServiceProvider Services => Scope;

    IServiceProvider Scope => AppScope ?? throw new InvalidOperationException("The test app does not run.");
}
