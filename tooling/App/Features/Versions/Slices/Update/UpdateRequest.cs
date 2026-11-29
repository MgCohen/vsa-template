namespace Umpire.Cli.Features.Versions.Slices.Update;

using Umpire.Cli.Plugins.Commands.Contracts.Requests;
using Umpire.Cli.Plugins.Commands.Domain.Shared;

sealed record UpdateRequest(string? Version) : IToolRequest<UpdateRequest, UpdateResponse> {
    public static readonly CommandOption VersionOption = new(["--version"], "version");

    public static CommandForm Form { get; } = new(
        ["update"],
        "Moves the Umpire packages of the app to the version of this tool, or to <version>.",
        11) { Options = [VersionOption] };

    public static UpdateRequest From(ToolCall call) => new(call.Input(Form).Value(VersionOption));
}
