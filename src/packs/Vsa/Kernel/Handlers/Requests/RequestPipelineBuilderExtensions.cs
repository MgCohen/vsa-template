namespace Umpire.Vsa.Handlers.Requests;

using Umpire.Messages.Handlers;

public static class RequestPipelineBuilderExtensions {
    public static PipelineBuilder CallsRequestHandlers(this PipelineBuilder builder) =>
        builder.Calls(typeof(RequestHandlerCall<,>));
}
