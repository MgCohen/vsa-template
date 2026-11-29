namespace Composition.Tests.Bus.Lonely;

using Umpire.Vsa.Contracts.Requests;

public sealed record LonelyRequest : IRequest<LonelyResponse>;

public sealed record LonelyResponse : IResponse;
