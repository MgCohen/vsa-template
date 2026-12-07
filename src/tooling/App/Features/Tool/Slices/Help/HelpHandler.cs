namespace Umpire.Cli.Features.Tool.Slices.Help;

using Umpire.Cli.Plugins.Commands.Domain.Shared;
using Umpire.Cli.Plugins.Commands.Handlers.Requests;
using Umpire.Kernels;

sealed class HelpHandler(AppTypes types) : ToolHandler<HelpRequest, HelpResponse> {
    internal static string Usage(IReadOnlyList<CommandForm> commands) {
        var listed = commands.Where(command => command.Listed).OrderBy(command => command.Order).ToList();
        var width = listed.Max(command => command.Usage.Length) + 3;
        var lines = listed.Select(command => $"  {command.Usage.PadRight(width)}{command.Summary}");
        return $"Usage:{Environment.NewLine}{string.Join(Environment.NewLine, lines)}";
    }

    protected override Task<HelpResponse> Run(HelpRequest request, CancellationToken ct) {
        var commands = CommandForms.Of(types.Declared()).Select(form => form.Form).ToList();
        if (request.Args is not ([] or ["-h" or "--help" or "help"])) {
            throw new UmpireException($"Unknown command: {string.Join(' ', request.Args)}"
                + $"{Environment.NewLine}{Environment.NewLine}{Usage(commands)}");
        }
        Console.WriteLine(Usage(commands));
        return Task.FromResult(new HelpResponse(0));
    }
}
