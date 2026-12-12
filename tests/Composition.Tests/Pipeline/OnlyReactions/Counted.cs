namespace Composition.Tests.Pipeline.OnlyReactions;

using Umpire.Messages.Contracts;

public sealed record Counted : IMessage<int>;

public interface ICountedReaction : IHandler<Counted>;
