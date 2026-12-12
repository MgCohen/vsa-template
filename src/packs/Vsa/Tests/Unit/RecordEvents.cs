namespace Umpire.Vsa.Testing.Unit;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Events;

sealed class RecordEvents(RecordedEvents events) : IntegrationEventHandler<IntegrationEvent> {
    public override Task<Result> HandleAsync(IEnvelope<IntegrationEvent> envelope) {
        events.Add(envelope.Message);
        return Done;
    }
}
