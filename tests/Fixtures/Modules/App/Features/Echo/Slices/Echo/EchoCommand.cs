namespace Echo.Slices.Echo;

using Umpire.Messages.Contracts;

public sealed record EchoCommand(string Text) : ICommand<string>;
