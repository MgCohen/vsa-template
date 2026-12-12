namespace Arena.Slices.Duel;

using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class TagHook : BeforeHook<ArenaMove> {
    public override Task<ArenaMove> BeforeAsync(IEnvelope<ArenaMove> envelope) {
        envelope.Items["tag"] = "arena";
        return Task.FromResult(envelope.Message);
    }
}
