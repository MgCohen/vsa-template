namespace Umpire.Vsa.Handlers.Requests;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public static class RequestHandlerServiceCollectionExtensions {
    public static IServiceCollection AddRequestHandlers(this IServiceCollection services) =>
        services.AddPipeline(new PipelineBuilder(typeof(IRequest<>))
            .HandlersOf(typeof(RequestHandler<,>))
            .SingleHandler()
            .EndsRun()
            .CallsRequestHandlers());
}
