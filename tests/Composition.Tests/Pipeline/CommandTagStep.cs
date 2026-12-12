namespace Composition.Tests.Pipeline;

using Arena.Slices.Duel;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class CommandTagStep(ArenaLog log) : BeforeStep {
    public override Task<object> BeforeAsync(Envelope envelope) {
        log.Add($"command:{envelope.Message.GetType().Name}");
        return Task.FromResult(envelope.Message);
    }
}
