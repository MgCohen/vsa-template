namespace Baseline;

public interface IRequest<TResponse>;

public interface IRequestHandler<TRequest, TResponse> where TRequest : IRequest<TResponse> {
    Task<TResponse> Handle(TRequest request);
}

public interface IEventHandler<TEvent> {
    Task Handle(TEvent e);
}

public interface IOutHandler;

public sealed class Bus(IServiceProvider scope) {
    public Task<TResponse> Send<TRequest, TResponse>(TRequest request) where TRequest : IRequest<TResponse> =>
        scope.GetRequiredService<IRequestHandler<TRequest, TResponse>>().Handle(request);

    public async Task Publish<TEvent>(TEvent e, bool withOut = true) {
        foreach (var handler in scope.GetServices<IEventHandler<TEvent>>()) {
            if (withOut || handler is not IOutHandler) {
                await handler.Handle(e);
            }
        }
    }
}
