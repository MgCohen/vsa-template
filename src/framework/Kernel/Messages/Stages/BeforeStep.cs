namespace Umpire.Messages.Handlers;

using Umpire.Messages.Contracts;

public abstract class BeforeStep : IBeforeCall {
    public virtual TriggerScope? Scope => null;

    public virtual int Priority => 0;

    public abstract Task<object> BeforeAsync(Envelope envelope);

    Task<object> IBeforeCall.CallAsync(Envelope envelope) => BeforeAsync(envelope);
}

public abstract class BeforeStep<TMessage> : BeforeStep where TMessage : class {
    public abstract Task<TMessage> BeforeAsync(IEnvelope<TMessage> envelope);

    public sealed override async Task<object> BeforeAsync(Envelope envelope) =>
        await BeforeAsync((IEnvelope<TMessage>)envelope);
}
