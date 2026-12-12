namespace Notes.Features.Notebook.Slices.DeleteNote;

using Umpire.Vsa.Events;

public sealed record NoteDeleted(Guid NoteId) : IntegrationEvent;
