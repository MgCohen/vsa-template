namespace Composition.Tests.Pipeline.Hooked;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class EachMessageHook(IServiceProvider services) : AfterHook<object> {
    public override Task AfterAsync(IEnvelope<object> envelope, IMessageResult outcome) {
        services.GetService<MessageHookLog>()?.Lines.Add(envelope.Message.GetType().Name);
        return Task.CompletedTask;
    }
}
