namespace Umpire.Vsa.Handlers.Events;

using Umpire.Messages.Handlers;

public static class EventPipelineBuilderExtensions {
    public static PipelineBuilder CallsEventHandlers(this PipelineBuilder builder) =>
        builder.Calls(typeof(EventHandlerCall<>));
}
