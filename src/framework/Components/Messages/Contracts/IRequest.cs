namespace Umpire.Messages.Contracts;

public interface IRequest;

public interface IRequest<TResponse> : IRequest, IMessage<TResponse> where TResponse : IResponse;
