namespace VsaApp.Features.Notebook.Slices.Ping;

using Umpire.Messages.Contracts;

public sealed record PingRequest : IRequest<PingResponse> {
    public static Effect Effect => Effect.Read;
}
