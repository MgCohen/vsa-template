namespace Umpire.Messages.Contracts;

public interface IHandler;

public interface IHandler<in TMessage> : IHandler where TMessage : class;

public interface IHandler<in TMessage, TResponse> : IHandler<TMessage> where TMessage : class, IMessage<TResponse> {
    Task<Result<TResponse>> HandleAsync(IEnvelope<TMessage> envelope);
}
