namespace VsaApp.Features.Notebook.Slices.GetNote;

using Umpire.Messages.Contracts;

public sealed record GetNoteRequest(string Title) : IRequest<GetNoteResponse> {
    public static Effect Effect => Effect.Read;
}
