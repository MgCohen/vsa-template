namespace SessionNotes.Plugins.Sessions.Handlers.Events;

using Microsoft.Extensions.DependencyInjection;
using SessionNotes.Plugins.Sessions.Infrastructure;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Contracts.Events;
using Umpire.Vsa.Handlers.Events;

public sealed class OperationOut<TEvent>(SessionHub hub, Session session, SessionSlot slot)
    : IIntegrationEventHandler<TEvent> where TEvent : IntegrationEvent {
    public async Task<Result<Unit>> HandleAsync(IEnvelope<TEvent> envelope) {
        if (slot.IsUnit) {
            await hub.InAsync(session, envelope.Message);
        }
        hub.Out(envelope.Message, session);
        return Unit.Value;
    }
}
