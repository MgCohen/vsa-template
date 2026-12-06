namespace ViewSpike.Features.Notebook.Slices.CopyNote;

using Umpire.Vsa.Contracts.Requests;

public sealed record CopyNoteResponse(Guid Id) : IResponse;
