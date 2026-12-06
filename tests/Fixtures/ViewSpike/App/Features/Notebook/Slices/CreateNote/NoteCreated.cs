namespace ViewSpike.Features.Notebook.Slices.CreateNote;

using Umpire.Vsa.Contracts.Events;

public sealed record NoteCreated(Guid NoteId, string Title, string Body, bool Pinned) : IntegrationEvent;
