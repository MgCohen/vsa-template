namespace Composition.Tests.Pipeline.Hooked;

using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;

public sealed record Knocked(string Door) : IntegrationEvent;

public sealed class KnockedHandler(HookLog log) : IntegrationEventHandler<Knocked> {
    public override Task<Result<Unit>> HandleAsync(IEnvelope<Knocked> envelope) {
        log.Lines.Add($"handle:{envelope.Message.Door}");
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }
}

public sealed class BeforeKnockedHook(HookLog log) : BeforeHook<Knocked> {
    public override Task<Knocked> BeforeAsync(IEnvelope<Knocked> envelope) {
        log.Lines.Add("before:Knocked");
        return Task.FromResult(envelope.Message);
    }
}

public sealed class AfterKnockedHook(HookLog log) : AfterHook<Knocked> {
    public override Task AfterAsync(IEnvelope<Knocked> envelope, IMessageResult outcome) {
        log.Lines.Add($"after:Knocked:{outcome.IsSuccess}");
        return Task.CompletedTask;
    }
}
