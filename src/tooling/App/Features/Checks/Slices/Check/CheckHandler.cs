namespace Umpire.Cli.Features.Checks.Slices.Check;

using Umpire.Cli.Plugins.Commands.Domain.Shared;
using Umpire.Cli.Plugins.Commands.Handlers.Requests;
using Umpire.Cli.Plugins.Commands.Infrastructure;

sealed class CheckHandler : ToolHandler<CheckRequest, CheckResponse> {
    static readonly string[] configurations = ["Debug", "Release"];

    protected override async Task<CheckResponse> Run(CheckRequest request, CancellationToken ct) {
        var block = RootProject.AppOfCurrentFolder();
        var configuration = request.Configuration;
        if (configuration is not null && !configurations.Contains(configuration, StringComparer.OrdinalIgnoreCase)) {
            throw new UmpireException($"Give -c Debug or -c Release, not -c {configuration}. "
                + "The rule engine finds the configuration in the output folder, and it knows only these two.");
        }
        var project = Path.Combine(block, RootProject.Name(block) + ".csproj");
        Console.WriteLine($"Checking {block}: the build runs the rule engine of the app.");
        var exitCode = await Dotnet.StreamWithoutNodeReuse(block, BuildArguments(project, request), ct)
            .ConfigureAwait(false);
        return new CheckResponse(exitCode);
    }

    // The UmpireCheck target of the build runs the engine after the build. It owns the engine file, the roll-forward
    // value and the texts of UMP030003 (no engine) and UMP030004 (engine crash). The tool makes these two codes errors.
    internal static IReadOnlyList<string> BuildArguments(string project, CheckRequest request) {
        string[] configuration = request.Configuration is { } name ? ["-c", name] : [];
        string[] mode = request.Mode is { } value ? [$"-p:UmpireCheckMode={value}"] : [];
        return ["build", project, "-nologo", "-p:UmpireCheck=true", "-warnAsError:UMP030003;UMP030004",
            .. configuration, .. mode];
    }
}
