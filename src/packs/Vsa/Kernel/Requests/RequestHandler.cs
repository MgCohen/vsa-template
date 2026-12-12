namespace Umpire.Vsa.Requests;

using Umpire.Markers;
using Umpire.Messages.Contracts;

[AutoRegister]
public abstract class RequestHandler<TRequest, TResponse> : IHandler<TRequest, TResponse>
    where TRequest : class, IRequest<TResponse>
    where TResponse : IResponse {
    public TriggerScope? Scope => TriggerScope.EachPublish;

    public virtual int Priority => 0;

    public abstract Task<Result<TResponse>> HandleAsync(IEnvelope<TRequest> envelope);
}
