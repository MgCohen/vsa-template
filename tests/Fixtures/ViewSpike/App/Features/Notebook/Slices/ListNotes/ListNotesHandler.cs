namespace ViewSpike.Features.Notebook.Slices.ListNotes;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;
using Umpire.Vsa.Infrastructure;
using ViewSpike.Features.Notebook.Domain;

sealed class ListNotesHandler(IRepository<Note, NoteId> notes) : RequestHandler<ListNotesRequest, ListNotesResponse> {
    public override async Task<Result<ListNotesResponse>> HandleAsync(IEnvelope<ListNotesRequest> envelope) {
        var all = await notes.ListAsync(_ => true, envelope.Cancellation);
        var ordered = all.OrderByDescending(n => n.Pinned).ThenBy(n => n.Title);
        return new ListNotesResponse([.. ordered.Select(n => new NoteDto(n.Id.Value, n.Title, n.Body, n.Pinned))]);
    }
}
