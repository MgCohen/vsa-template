namespace SessionNotes.Features.Notebook.Slices.CreateNote;

using Umpire.Vsa.Contracts.Requests;

public sealed record CreateNoteRequest(string Title) : IRequest<CreateNoteResponse>;
