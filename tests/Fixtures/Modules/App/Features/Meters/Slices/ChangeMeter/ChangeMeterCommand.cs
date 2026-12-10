namespace Meters.Slices.ChangeMeter;

using Umpire.Vsa.Commands;

public sealed record ChangeMeterCommand<T>(int Delta) : ICommand<string> where T : struct;
