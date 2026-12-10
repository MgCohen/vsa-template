namespace Echo.Slices.Echo;

using Umpire.Vsa.Commands;

public sealed record EchoCommand(string Text) : ICommand<string>;
