namespace Umpire.Messages.Handlers;

using Umpire.Messages.Contracts;

interface IHandleCall {
    Task<IMessageResult> CallAsync(object handler, Envelope envelope);
}

sealed class HandleCall<TMessage, TResponse> : IHandleCall where TMessage : class, IMessage<TResponse> {
    public async Task<IMessageResult> CallAsync(object handler, Envelope envelope) =>
        await ((IHandler<TMessage, TResponse>)handler).HandleAsync((IEnvelope<TMessage>)envelope);
}

static class HandleCalls {
    internal static IHandleCall For(RouteHandler handler) =>
        (IHandleCall)Activator.CreateInstance(typeof(HandleCall<,>).MakeGenericType(
            handler.Message, MessageTypes.ResponseOfHandler(handler.Handler, handler.Message)))!;
}
