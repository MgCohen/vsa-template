namespace Umpire.Vsa.Handlers.Events;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Vsa.Contracts.Events;
using Umpire.Messages.Handlers;

public static class EventHandlerServiceCollectionExtensions {
    public static IServiceCollection AddEventHandlers(this IServiceCollection services) =>
        services.AddPipeline(new PipelineBuilder<IntegrationEvent>()
            .HandlersOf(typeof(IIntegrationEventHandler<>))
            .CallsEventHandlers()
            .HooksOf(typeof(BeforeEventHook<>), typeof(AfterEventHook<>)));
}
