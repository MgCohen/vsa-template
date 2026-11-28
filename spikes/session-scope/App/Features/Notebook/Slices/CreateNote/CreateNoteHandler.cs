namespace SessionNotes.Features.Notebook.Slices.CreateNote;

using SessionNotes.Features.Notebook.Infrastructure;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Contracts.Events;
using Umpire.Vsa.Handlers.Requests;

sealed class CreateNoteHandler(NoteStore store, IIntegrationEventPublisher events)
    : RequestHandler<CreateNoteRequest, CreateNoteResponse> {
    static readonly Error TitleRequired = new("notes.title_required", "A note must have a title.");

    public override async Task<Result<CreateNoteResponse>> HandleAsync(IEnvelope<CreateNoteRequest> envelope) {
        if (string.IsNullOrWhiteSpace(envelope.Message.Title)) {
            return TitleRequired;
        }
        var id = Guid.NewGuid();
        store.Add(id, envelope.Message.Title);
        await events.PublishAsync(new NoteCreated(id, envelope.Message.Title), envelope.Cancellation);
        return new CreateNoteResponse(id);
    }
}
