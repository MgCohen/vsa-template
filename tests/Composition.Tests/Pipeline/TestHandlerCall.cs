namespace Composition.Tests.Pipeline;

using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class TestHandlerCall<TMessage, TResponse> : HandlerCall<ITestHandler<TMessage, TResponse>, TMessage>
    where TMessage : class, IMessage<TResponse> {
    public override async Task<IMessageResult> CallAsync(
        ITestHandler<TMessage, TResponse> handler, IEnvelope<TMessage> envelope) =>
        await handler.HandleAsync(envelope);
}
