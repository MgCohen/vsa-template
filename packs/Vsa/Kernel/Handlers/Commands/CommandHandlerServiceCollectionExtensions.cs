namespace Umpire.Vsa.Handlers.Commands;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Vsa.Contracts.Commands;
using Umpire.Messages.Handlers;

public static class CommandHandlerServiceCollectionExtensions {
    public static IServiceCollection AddCommandHandlers(this IServiceCollection services) =>
        services.AddPipeline(new PipelineBuilder(typeof(ICommand<>))
            .HandlersOf(typeof(CommandHandler<,>))
            .SingleHandler()
            .EndsRun()
            .CallsCommandHandlers()
            .HooksOf(typeof(BeforeCommandHook<>), typeof(AfterCommandHook<,>)));
}
