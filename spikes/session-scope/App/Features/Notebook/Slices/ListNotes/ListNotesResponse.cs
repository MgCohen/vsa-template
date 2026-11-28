namespace SessionNotes.Features.Notebook.Slices.ListNotes;

using Umpire.Vsa.Contracts.Requests;

public sealed record ListNotesResponse(IReadOnlyList<NoteDto> Notes) : IResponse;

public sealed record NoteDto(Guid Id, string Title);
