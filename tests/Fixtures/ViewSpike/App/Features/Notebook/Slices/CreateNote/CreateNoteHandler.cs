namespace ViewSpike.Features.Notebook.Slices.CreateNote;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;
using Umpire.Vsa.Infrastructure;
using ViewSpike.Features.Notebook.Domain;

sealed class CreateNoteHandler(IRepository<Note, NoteId> notes, IBus bus)
    : RequestHandler<CreateNoteRequest, CreateNoteResponse> {
    static readonly Error titleRequired = new("notes.title_required", "A note must have a title.");
    static readonly Error titleTooLong =
        new("notes.title_too_long", $"A title must have {Note.MaxTitleLength} characters or fewer.");

    public override async Task<Result<CreateNoteResponse>> HandleAsync(IEnvelope<CreateNoteRequest> envelope) {
        var request = envelope.Message;
        if (!Note.IsValidTitle(request.Title)) {
            return string.IsNullOrWhiteSpace(request.Title) ? titleRequired : titleTooLong;
        }
        var note = Note.Create(request.Title, request.Body, request.Pinned);
        notes.Add(note);
        await notes.SaveChangesAsync(envelope.Cancellation);
        await bus.Publish(new NoteCreated(note.Id.Value, note.Title, note.Body, note.Pinned), envelope.Cancellation);
        return new CreateNoteResponse(note.Id.Value);
    }
}
