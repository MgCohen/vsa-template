namespace Composition.Tests.Pipeline.Hooked;

using Umpire.Messages.Contracts;

public sealed record Twice : IMessage<Unit>;

public sealed class FirstTwiceHandler(HookLog log) : IHandler<Twice, Unit> {
    public TriggerScope? Scope => TriggerScope.EachPublish;

    public int Priority => 0;

    public Task<Result<Unit>> HandleAsync(IEnvelope<Twice> envelope) {
        log.Lines.Add("first");
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }
}

public sealed class SecondTwiceHandler(HookLog log) : IHandler<Twice, Unit> {
    public TriggerScope? Scope => TriggerScope.EachPublish;

    public int Priority => 0;

    public Task<Result<Unit>> HandleAsync(IEnvelope<Twice> envelope) {
        log.Lines.Add("second");
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }
}
