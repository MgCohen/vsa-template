namespace SessionNotes.Features.Notebook.Slices.ListNotes;

using SessionNotes.Features.Notebook.Infrastructure;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;

sealed class ListNotesHandler(NoteStore store) : RequestHandler<ListNotesRequest, ListNotesResponse> {
    public override Task<Result<ListNotesResponse>> HandleAsync(IEnvelope<ListNotesRequest> envelope) =>
        Task.FromResult<Result<ListNotesResponse>>(new ListNotesResponse([.. store.All().Select(n => new NoteDto(n.Id, n.Title))]));
}
