namespace Umpire.Vsa.Testing.Unit;

using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Contracts.Events;

sealed class RecordEvents(RecordedEvents events) : HubStep {
    public override Task<Error?> BeforeAsync(object message, IServiceProvider services, CancellationToken ct) {
        if (message is IntegrationEvent published) {
            events.Add(published);
        }
        return Task.FromResult<Error?>(null);
    }
}
