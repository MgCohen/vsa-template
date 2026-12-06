namespace ViewSpike.Features.Notebook.Slices.ListNotes;

public sealed record NoteDto(Guid Id, string Title, string Body, bool Pinned);
