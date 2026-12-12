namespace Signals.Slices.Chime;

using Signals.Slices.Ring;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

sealed class ChimeHook(RingLog log) : AfterHook<Rang> {
    public override Task AfterAsync(IEnvelope<Rang> envelope, IMessageResult outcome) {
        log.AddHook($"chime:{envelope.Message.Bell}:{envelope.State}");
        return Task.CompletedTask;
    }
}
