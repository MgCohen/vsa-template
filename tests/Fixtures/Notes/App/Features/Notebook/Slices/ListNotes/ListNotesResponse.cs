namespace Notes.Features.Notebook.Slices.ListNotes;

using Umpire.Messages.Contracts;

public sealed record ListNotesResponse(IReadOnlyList<NoteDto> Notes) : IResponse;
