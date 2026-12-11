namespace Umpire.Vsa.Events;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Events;

public interface IIntegrationEventHandler<TEvent> : IHandler<TEvent, Unit> where TEvent : IntegrationEvent;
