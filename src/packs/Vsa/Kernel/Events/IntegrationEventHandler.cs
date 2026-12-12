namespace Umpire.Vsa.Events;

using Umpire.Markers;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Events;

[AutoRegister]
public abstract class IntegrationEventHandler<TEvent> : IIntegrationEventHandler<TEvent> where TEvent : IntegrationEvent {
    public TriggerScope? Scope => TriggerScope.EachPublish;

    public virtual int Priority => 0;

    protected static Task<Result<Unit>> Done { get; } = Task.FromResult<Result<Unit>>(Unit.Value);

    public abstract Task<Result<Unit>> HandleAsync(IEnvelope<TEvent> envelope);
}
