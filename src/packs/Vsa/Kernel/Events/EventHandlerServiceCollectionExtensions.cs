namespace Umpire.Vsa.Events;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Vsa.Events;
using Umpire.Messages.Handlers;

public static class EventHandlerServiceCollectionExtensions {
    public static IServiceCollection AddEventHandlers(this IServiceCollection services, params Type[] exceptBases) {
        var pipeline = new PipelineBuilder<IntegrationEvent>()
            .HandlersOf(typeof(IIntegrationEventHandler<>))
            .CallsEventHandlers()
            .HooksOf(typeof(BeforeEventHook<>), typeof(AfterEventHook<>));
        foreach (var exceptBase in exceptBases ?? throw new ArgumentNullException(nameof(exceptBases))) {
            pipeline.Except(exceptBase);
        }
        return services.AddPipeline(pipeline);
    }
}
