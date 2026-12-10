namespace Umpire.Vsa.Events;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Events;

public interface IIntegrationEventHandler<TEvent> : IHandler<TEvent> where TEvent : IntegrationEvent {
    Task<Result<Unit>> HandleAsync(IEnvelope<TEvent> envelope);
}
