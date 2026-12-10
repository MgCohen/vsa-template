namespace Umpire.Vsa.Events;

using Umpire.Markers;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;

[AutoRegister]
public abstract class AfterEventHook<TEvent> : IAfterCall where TEvent : IntegrationEvent {
    public abstract Task AfterAsync(IEnvelope<TEvent> envelope);

    Task IAfterCall.CallAsync(Envelope envelope) => AfterAsync((IEnvelope<TEvent>)envelope);
}
