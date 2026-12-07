namespace Notes.Features.Notebook.Slices.DeleteNote;

using Umpire.Messages.Contracts;

public sealed record DeleteNoteResponse(Guid Id) : IResponse;
