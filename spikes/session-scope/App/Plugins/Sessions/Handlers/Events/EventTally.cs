namespace SessionNotes.Plugins.Sessions.Handlers.Events;

using SessionNotes.Plugins.Sessions.Infrastructure;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Contracts.Events;
using Umpire.Vsa.Handlers.Events;

public sealed class EventTally<TEvent>(SessionTally tally) : ISessionHandler, IIntegrationEventHandler<TEvent>
    where TEvent : IntegrationEvent {
    public Task<Result<Unit>> HandleAsync(IEnvelope<TEvent> envelope) {
        tally.Add(typeof(TEvent).Name);
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }
}
