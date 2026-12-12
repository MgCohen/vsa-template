namespace Composition.Tests.Bus.Thunder;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;
using Umpire.Vsa.Presenters;

public sealed class ThunderModule : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton<ThunderLog>();
}

public sealed class ThunderLog {
    public List<string> Lines { get; } = [];
}

public sealed record Thundered : IntegrationEvent;

public sealed class FirstRumble(ThunderLog log) : IntegrationEventHandler<Thundered> {
    public override Task<Result> HandleAsync(IEnvelope<Thundered> envelope) {
        log.Lines.Add("first");
        return Done;
    }
}

public sealed class SecondRumble(ThunderLog log) : IntegrationEventHandler<Thundered> {
    public override Task<Result> HandleAsync(IEnvelope<Thundered> envelope) {
        log.Lines.Add("second");
        return Done;
    }
}

public sealed class ThirdRumble(ThunderLog log) : IntegrationEventHandler<Thundered> {
    public override Task<Result> HandleAsync(IEnvelope<Thundered> envelope) {
        log.Lines.Add("third");
        return Done;
    }
}

public sealed class ThunderPresenter(IBus bus, ThunderLog log) : Presenter(bus), IIntegrationEventHandler<Thundered> {
    public Task<Result> HandleAsync(IEnvelope<Thundered> envelope) {
        log.Lines.Add("presenter");
        return Task.FromResult(Result.Success);
    }
}

public sealed class ThunderAfter(ThunderLog log) : AfterHook<Thundered> {
    public override Task AfterAsync(IEnvelope<Thundered> envelope, IMessageResult outcome) {
        log.Lines.Add("after");
        return Task.CompletedTask;
    }
}
