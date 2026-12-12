namespace Rules.Tests.Glow;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Events;
using Umpire.Vsa.Presenters;

public sealed record Glowed : IntegrationEvent;

public sealed class GlowLog {
    public List<string> Lines { get; } = [];
}

public sealed class GlowModule : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton<GlowLog>();
}

public sealed class GlowPresenter(IBus bus, GlowLog log) : Presenter(bus), IIntegrationEventHandler<Glowed> {
    public Task<Result> HandleAsync(IEnvelope<Glowed> envelope) {
        log.Lines.Add("presenter");
        return Task.FromResult(Result.Success);
    }
}
