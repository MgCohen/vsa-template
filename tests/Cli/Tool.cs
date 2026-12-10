using Umpire.Cli;
using Umpire.Cli.Host;
using Umpire.Cli.Plugins.Commands.Domain.Shared;
using Umpire.Kernels;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

namespace Cli.Tests;

static class Tool {
    public static ToolCommands Commands { get; } = ToolCommands.Of([.. typeof(ToolHost).Assembly.GetTypes()]);

    public static int Run(params string[] args) {
        var host = new TestToolHost();
        var running = AppBuilder<UmpireTool>
            .WithHost(host)
            .WithModules(ToolModules.All())
            .WithSettings(new NoSettings())
            .Run();
        try {
            var request = Commands.Request(args, host.Services);
            if (request.Error is { } notValid) {
                throw new UmpireException(notValid.Message);
            }
            var result = host.Services.GetRequiredService<Bus>().PublishObject(request.Value).GetAwaiter().GetResult();
            return result.Error is { } error ? throw new UmpireException(error.Message) : result.Value is IExitCode code ? code.ExitCode : 0;
        } finally {
            running.Stop();
        }
    }

    public sealed class TestToolHost : LocalHost {
        public IServiceProvider Services => AppScope!;
    }
}
