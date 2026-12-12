namespace Umpire.Vsa.Events;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Vsa.Events;
using Umpire.Messages.Handlers;

public static class EventHandlerServiceCollectionExtensions {
    public static IServiceCollection AddEventHandlers(this IServiceCollection services) =>
        services.AddPipeline(new PipelineBuilder<IntegrationEvent>());
}
