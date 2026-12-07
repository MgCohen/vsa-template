namespace Notes.Features.Notebook.Slices.CreateNote;

using Umpire.Messages.Contracts;

public sealed record CreateNoteRequest(Guid AuthorId, string Title) : IRequest<CreateNoteResponse>;
