namespace Greet.Slices.Greet;

using Umpire.Messages.Contracts;

public sealed record GreetResponse(string Text, int ExitCode) : IResponse, IExitCode;
