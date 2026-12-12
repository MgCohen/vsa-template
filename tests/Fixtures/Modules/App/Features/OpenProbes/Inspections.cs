namespace OpenProbes;

using Umpire.Markers;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public interface IInspected;

[AutoClose]
public sealed record Inspected : IMessage<string>, IInspected;

public sealed record Examined : IMessage<string>, IInspected;

public sealed class ExaminedResponder : IHandler<Examined, string> {
    public TriggerScope? Scope => TriggerScope.EachPublish;

    public int Priority => 0;

    public Task<Result<string>> HandleAsync(IEnvelope<Examined> envelope) =>
        Task.FromResult<Result<string>>(nameof(ExaminedResponder));
}

public sealed class InspectedResponder : IHandler<Inspected, string> {
    public TriggerScope? Scope => TriggerScope.EachPublish;

    public int Priority => 0;

    public Task<Result<string>> HandleAsync(IEnvelope<Inspected> envelope) =>
        Task.FromResult<Result<string>>(nameof(InspectedResponder));
}

public sealed class OpenCheck<TMessage>(ProbeLog log) : Validator<TMessage> where TMessage : class, IInspected {
    public override Error? Validate(IEnvelope<TMessage> envelope) {
        log.Add($"OpenCheck {envelope.Message.GetType().Name}");
        return null;
    }
}

public sealed class OpenAfterHook<TMessage>(ProbeLog log) : AfterHook<TMessage> where TMessage : class, IInspected {
    public override Task AfterAsync(IEnvelope<TMessage> envelope, IMessageResult outcome) {
        log.Add($"OpenAfterHook {envelope.Message.GetType().Name}");
        return Task.CompletedTask;
    }
}
