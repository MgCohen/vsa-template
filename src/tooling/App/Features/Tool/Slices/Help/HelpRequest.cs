namespace Umpire.Cli.Features.Tool.Slices.Help;

using Umpire.Cli.Plugins.Commands.Contracts.Requests;
using Umpire.Cli.Plugins.Commands.Domain.Shared;

sealed record HelpRequest(IReadOnlyList<string> Args)
    : IToolRequest<HelpRequest, HelpResponse> {
    public static CommandForm Form { get; } = new(["help"], "Shows the usage of the tool.", 0) { Listed = false };
}
