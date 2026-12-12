namespace Umpire.Vsa.Events;

using Umpire.Markers;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Events;

[AutoRegister]
public abstract class IntegrationEventHandler<TEvent> : IIntegrationEventHandler<TEvent> where TEvent : IntegrationEvent {
    public TriggerScope? Scope => TriggerScope.EachPublish;

    public virtual int Priority => 0;

    protected static Task<Result> Done { get; } = Task.FromResult(Result.Success);

    public abstract Task<Result> HandleAsync(IEnvelope<TEvent> envelope);
}
