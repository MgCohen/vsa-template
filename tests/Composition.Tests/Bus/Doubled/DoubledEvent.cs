namespace Composition.Tests.Bus.Doubled;

using Umpire.Messages.Contracts;

public sealed record DoubledEvent : IMessage<Unit>;
