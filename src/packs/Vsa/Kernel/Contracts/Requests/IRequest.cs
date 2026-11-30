namespace Umpire.Vsa.Contracts.Requests;

using Umpire.Messages.Contracts;

public interface IRequest<TResponse> : IMessage<TResponse> where TResponse : IResponse;
