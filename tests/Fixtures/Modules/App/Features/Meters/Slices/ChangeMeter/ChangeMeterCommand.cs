namespace Meters.Slices.ChangeMeter;

using Umpire.Messages.Contracts;

public sealed record ChangeMeterCommand<T>(int Delta) : ICommand<string> where T : struct;
