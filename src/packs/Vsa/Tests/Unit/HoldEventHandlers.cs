namespace Umpire.Vsa.Testing.Unit;

using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;

sealed class HoldEventHandlers(RecordedEvents events) : BeforeStep<IntegrationEvent> {
    public override Task<IntegrationEvent> BeforeAsync(IEnvelope<IntegrationEvent> envelope) {
        if (!events.RunHandlers) {
            envelope.EndRun();
        }
        return Task.FromResult(envelope.Message);
    }
}
