namespace ViewSpike.Features.Notebook.Slices.DeleteNote;

using ViewSpike.Features.Notebook.Domain;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;
using Umpire.Vsa.Infrastructure;

sealed class DeleteNoteHandler(IRepository<Note, NoteId> notes, IBus bus)
    : RequestHandler<DeleteNoteRequest, DeleteNoteResponse> {
    static readonly Error notFound = new("notes.not_found", "The note does not exist.");

    public override async Task<Result<DeleteNoteResponse>> HandleAsync(IEnvelope<DeleteNoteRequest> envelope) {
        if (await notes.GetAsync(new NoteId(envelope.Message.Id), envelope.Cancellation) is not { } note) {
            return notFound;
        }
        notes.Remove(note);
        await notes.SaveChangesAsync(envelope.Cancellation);
        await bus.Publish(new NoteDeleted(envelope.Message.Id), envelope.Cancellation);
        return new DeleteNoteResponse(envelope.Message.Id);
    }
}
