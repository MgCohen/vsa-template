namespace ViewSpike.Features.Notebook.Slices.CreateNote;

using Umpire.Vsa.Contracts.Requests;

public sealed record CreateNoteRequest(string Title, string Body, bool Pinned) : IRequest<CreateNoteResponse>;
