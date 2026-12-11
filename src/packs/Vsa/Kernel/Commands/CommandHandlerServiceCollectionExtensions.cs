namespace Umpire.Vsa.Commands;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Vsa.Commands;
using Umpire.Messages.Handlers;

public static class CommandHandlerServiceCollectionExtensions {
    public static IServiceCollection AddCommandHandlers(this IServiceCollection services) =>
        services.AddPipeline(new PipelineBuilder(typeof(ICommand<>))
            .SingleHandler()
            .EndsRun()
            .CallsCommandHandlers());
}
