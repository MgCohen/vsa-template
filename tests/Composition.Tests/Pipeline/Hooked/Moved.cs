namespace Composition.Tests.Pipeline.Hooked;

using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public record Moved(int Distance, bool Trip) : IMessage<Unit>;

public sealed record Hopped(int Distance, bool Trip) : Moved(Distance, Trip);

public sealed class HoppedHandler(HookLog log) : IHandler<Hopped, Unit> {
    public TriggerScope? Scope => TriggerScope.EachPublish;

    public int Priority => 0;

    public Task<Result<Unit>> HandleAsync(IEnvelope<Hopped> envelope) {
        log.Lines.Add($"hop:{envelope.Message.Distance}");
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }
}

public sealed class MovedHandler(HookLog log) : IHandler<Moved, Unit> {
    public TriggerScope? Scope => TriggerScope.EachPublish;

    public int Priority => 0;

    public const string TripCode = "moved.trip";

    public Task<Result<Unit>> HandleAsync(IEnvelope<Moved> envelope) {
        log.Lines.Add($"move:{envelope.Message.Distance}");
        return Task.FromResult<Result<Unit>>(
            envelope.Message.Trip ? new Error(TripCode, "The move trips.") : Unit.Value);
    }
}

public sealed class LongerHopHook(HookLog log) : BeforeHook<Hopped> {
    public override Task<Hopped> BeforeAsync(IEnvelope<Hopped> envelope) {
        log.Lines.Add("before:Hopped");
        return Task.FromResult(envelope.Message with { Distance = envelope.Message.Distance + 1 });
    }
}

public sealed class AfterHopHook(HookLog log) : AfterHook<Hopped> {
    public override Task AfterAsync(IEnvelope<Hopped> envelope, IMessageResult outcome) {
        log.Lines.Add($"after:Hopped:{outcome.IsSuccess}");
        return Task.CompletedTask;
    }
}
