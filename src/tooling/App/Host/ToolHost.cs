namespace Umpire.Cli.Host;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Cli.Plugins.Commands.Domain.Shared;
using Umpire.Hosts.Console;
using Umpire.Kernels;
using Umpire.Messages.Contracts;

public sealed class ToolHost : ConsoleHost {
    IReadOnlyList<string> line = [];
    ToolCommands commands = ToolCommands.Of([]);

    public ToolHost(string[] args) : base(args) {
    }

    protected override IServiceCollection CreateServices() {
        line = Args;
        Args = [];
        return base.CreateServices();
    }

    protected override void Configure(IServiceCollection services, AppTypes types) {
        base.Configure(services, types);
        commands = ToolCommands.Of(types.Declared());
    }

    protected override Result<object> RequestOf(IServiceProvider provider) {
        try {
            return commands.Request(line, provider);
        } catch (Exception e) {
            return new Error(UmpireException.Code, e.Message);
        }
    }

    protected override bool CancelsOnSignal(object request) => commands.CancelsOnSignal(line);
}
