namespace Notes.Features.Ping.Slices.Ping;

using Umpire.Messages.Contracts;

public sealed record PingRequest : IRequest<PingResponse> {
    public static Effect Effect => Effect.Read;
}
