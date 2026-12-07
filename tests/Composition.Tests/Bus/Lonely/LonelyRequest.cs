namespace Composition.Tests.Bus.Lonely;

using Umpire.Messages.Contracts;

public sealed record LonelyRequest : IRequest<LonelyResponse>;

public sealed record LonelyResponse : IResponse;
