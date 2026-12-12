namespace Composition.Tests.Pipeline.Hooked;

using Umpire.Messages.Contracts;

public sealed record Bare : IMessage<Unit>;

public sealed class BareHandler(HookLog log) : IHandler<Bare, Unit> {
    public TriggerScope? Scope => TriggerScope.EachPublish;

    public int Priority => 0;

    public Task<Result<Unit>> HandleAsync(IEnvelope<Bare> envelope) {
        log.Lines.Add("handle:Bare");
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }
}
