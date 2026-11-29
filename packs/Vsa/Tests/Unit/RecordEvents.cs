namespace Umpire.Vsa.Testing.Unit;

using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Contracts.Events;

sealed class RecordEvents(RecordedEvents events) : BeforeStep<IntegrationEvent> {
    public override Task<IntegrationEvent> BeforeAsync(IEnvelope<IntegrationEvent> envelope) {
        events.Add(envelope.Message);
        if (!events.RunHandlers) {
            envelope.EndRun();
        }
        return Task.FromResult(envelope.Message);
    }
}
