namespace Composition.Tests.Pipeline.Hooked;

using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed record Chimed : IMessage<Unit>;

public sealed class ChimedHookAndHandler(HookLog log) : BeforeHook<Chimed>, IHandler<Chimed, Unit> {
    public override Task<Chimed> BeforeAsync(IEnvelope<Chimed> envelope) {
        log.Lines.Add("hook:Chimed");
        return Task.FromResult(envelope.Message);
    }

    public Task<Result<Unit>> HandleAsync(IEnvelope<Chimed> envelope) {
        log.Lines.Add("handle:Chimed");
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }
}
