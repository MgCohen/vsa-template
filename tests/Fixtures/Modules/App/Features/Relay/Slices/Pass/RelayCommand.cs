namespace Relay.Slices.Pass;

using Umpire.Messages.Contracts;

public record RelayCommand<T>(T Value) : ICommand<string>;
