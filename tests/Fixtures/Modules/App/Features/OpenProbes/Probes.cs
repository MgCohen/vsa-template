namespace OpenProbes;

using Umpire.Markers;
using Umpire.Messages.Contracts;

public abstract record Probe<TResult> : IMessage<TResult>;

public sealed record CountProbe : Probe<int>;

public sealed record NameProbe : Probe<string>;

[AutoRegister]
public sealed class ProbeResponder<TResult>(ProbeLog log) : IHandler<Probe<TResult>, TResult> {
    public TriggerScope? Scope => TriggerScope.EachPublish;

    public int Priority => 0;

    public Task<Result<TResult>> HandleAsync(IEnvelope<Probe<TResult>> envelope) {
        log.Add($"ProbeResponder {typeof(TResult).Name} {envelope.Message.GetType().Name}");
        return Task.FromResult<Result<TResult>>(default(TResult)!);
    }
}
