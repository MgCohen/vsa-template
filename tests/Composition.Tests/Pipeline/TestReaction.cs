namespace Composition.Tests.Pipeline;

using Umpire.Messages.Contracts;

public interface ITestReaction<in TMessage> : IHandler<TMessage> where TMessage : class, IMessage {
    TriggerScope? IBehaviour.Scope => TriggerScope.EachPublish;

    int IBehaviour.Priority => 0;
}
