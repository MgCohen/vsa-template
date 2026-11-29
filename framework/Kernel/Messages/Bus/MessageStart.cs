namespace Umpire.Messages.Handlers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umpire.Kernels;

static class MessageStart {
    internal static void Check(IServiceProvider services) {
        if (services.GetService<Pipelines>() is not { } hub || services.GetService<AppTypes>() is null) {
            return;
        }
        var checks = services.GetService<MessageChecks>() ?? new MessageChecks();
        var log = services.GetService<ILoggerFactory>()?.CreateLogger("Umpire.Messages");
        var errors = new List<string>();
        hub.CheckStart(checks, (level, text) => {
            switch (level) {
                case MessageCheckLevel.Error:
                    errors.Add(text);
                    break;
                case MessageCheckLevel.Warning:
                    log?.LogWarning("{Check}", text);
                    break;
                case MessageCheckLevel.Info:
                    log?.LogInformation("{Check}", text);
                    break;
            }
        });
        if (errors.Count > 0) {
            throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        }
    }
}
