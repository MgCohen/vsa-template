namespace Relay.Slices.Pass;

using Umpire.Vsa.Commands;

public record RelayCommand<T>(T Value) : ICommand<string>;
