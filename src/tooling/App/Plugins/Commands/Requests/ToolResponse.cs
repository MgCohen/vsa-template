namespace Umpire.Cli.Plugins.Commands.Requests;

using Umpire.Messages.Contracts;

public abstract record ToolResponse(int ExitCode) : IResponse, IExitCode;
