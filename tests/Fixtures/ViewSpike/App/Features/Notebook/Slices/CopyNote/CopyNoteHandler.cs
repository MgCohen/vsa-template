namespace ViewSpike.Features.Notebook.Slices.CopyNote;

using ViewSpike.Features.Notebook.Domain;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;
using Umpire.Vsa.Infrastructure;
using Umpire.Vsa.Plugins.JsInterop.Contracts.Commands;

sealed class CopyNoteHandler(IRepository<Note, NoteId> notes, IBus bus)
    : RequestHandler<CopyNoteRequest, CopyNoteResponse> {
    static readonly Error notFound = new("notes.not_found", "The note does not exist.");

    public override async Task<Result<CopyNoteResponse>> HandleAsync(IEnvelope<CopyNoteRequest> envelope) {
        if (await notes.GetAsync(new NoteId(envelope.Message.Id), envelope.Cancellation) is not { } note) {
            return notFound;
        }
        var copied = await bus.Publish(new CopyText(TextOf(note)), envelope.Cancellation);
        return copied.IsSuccess ? new CopyNoteResponse(envelope.Message.Id) : copied.Error!;
    }

    static string TextOf(Note note) => note.Body.Length == 0 ? note.Title : $"{note.Title}\n\n{note.Body}";
}
