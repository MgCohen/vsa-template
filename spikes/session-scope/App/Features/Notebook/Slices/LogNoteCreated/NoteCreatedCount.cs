namespace SessionNotes.Features.Notebook.Slices.LogNoteCreated;

using SessionNotes.Features.Notebook.Slices.CreateNote;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Events;

sealed class NoteCreatedCount : IntegrationEventHandler<NoteCreated> {
    internal static int Total;

    public override Task<Result<Unit>> HandleAsync(IEnvelope<NoteCreated> envelope) {
        Interlocked.Increment(ref Total);
        return Done;
    }
}
