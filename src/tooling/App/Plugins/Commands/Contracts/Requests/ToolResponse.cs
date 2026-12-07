namespace Umpire.Cli.Plugins.Commands.Contracts.Requests;

using Umpire.Messages.Contracts;

public abstract record ToolResponse(int ExitCode) : IResponse, IExitCode;
