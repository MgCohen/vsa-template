namespace Till.Slices.Pick;

using Umpire.Messages.Contracts;

public sealed record PickCommand<T> : ICommand<string> where T : struct;
