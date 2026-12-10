namespace Till.Slices.Pick;

using Umpire.Vsa.Commands;

public sealed record PickCommand<T> : ICommand<string> where T : struct;
