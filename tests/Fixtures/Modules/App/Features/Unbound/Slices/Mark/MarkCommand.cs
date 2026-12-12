namespace Unbound.Slices.Mark;

using Umpire.Messages.Contracts;

public sealed record MarkCommand<T> : ICommand<int>;
