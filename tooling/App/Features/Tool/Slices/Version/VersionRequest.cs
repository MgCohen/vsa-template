namespace Umpire.Cli.Features.Tool.Slices.Version;

using Umpire.Cli.Plugins.Commands.Contracts.Requests;
using Umpire.Cli.Plugins.Commands.Domain.Shared;

sealed record VersionRequest : IToolRequest<VersionRequest, VersionResponse> {
    public static CommandForm Form { get; } =
        new(["version"], "Shows the version of the tool.", 12) { ExactLine = ["--version"] };

    public static VersionRequest From(ToolCall call) => new();
}
