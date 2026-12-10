namespace Umpire.Cli.Features.Versions.Slices.Update;

using Umpire.Cli.Plugins.Commands.Requests;

sealed record UpdateResponse(int ExitCode) : ToolResponse(ExitCode);
