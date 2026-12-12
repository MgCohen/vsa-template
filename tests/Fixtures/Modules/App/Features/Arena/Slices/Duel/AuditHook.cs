namespace Arena.Slices.Duel;

using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class AuditHook(ArenaLog log) : AfterHook<ArenaMove> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<ArenaMove> envelope, IMessageResult outcome) {
        log.Add($"audit:{envelope.Message.GetType().Name}:{envelope.State}");
        return Task.CompletedTask;
    }
}
