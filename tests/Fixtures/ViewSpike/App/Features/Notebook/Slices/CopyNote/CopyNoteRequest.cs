namespace ViewSpike.Features.Notebook.Slices.CopyNote;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Contracts.Requests;

public sealed record CopyNoteRequest(Guid Id) : IRequest<CopyNoteResponse> {
    public static Effect Effect => Effect.Read;
}
