namespace Composition.Tests.Pipeline;

using Umpire.Messages.Contracts;

public interface ITestHandler<in TMessage, TResponse> : IHandler<TMessage, TResponse>
    where TMessage : class, IMessage<TResponse> {
    TriggerScope? IBehaviour.Scope => TriggerScope.EachPublish;

    int IBehaviour.Priority => 0;
}
