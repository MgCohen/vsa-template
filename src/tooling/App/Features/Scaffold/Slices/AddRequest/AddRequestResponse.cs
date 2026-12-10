namespace Umpire.Cli.Features.Scaffold.Slices.AddRequest;

using Umpire.Cli.Plugins.Commands.Requests;

sealed record AddRequestResponse(int ExitCode) : ToolResponse(ExitCode);
