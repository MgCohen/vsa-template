namespace Umpire.Messages.Contracts;

public interface IBus {
    Task<Result<TResponse>> Publish<TResponse>(IMessage<TResponse> message, CancellationToken ct = default);

    IDisposable Subscribe<THandler>() where THandler : class;

    IDisposable Subscribe(object handler);
}
