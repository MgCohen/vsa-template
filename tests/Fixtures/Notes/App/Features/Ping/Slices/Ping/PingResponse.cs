namespace Notes.Features.Ping.Slices.Ping;

using Umpire.Messages.Contracts;

public sealed record PingResponse(string Message) : IResponse;
