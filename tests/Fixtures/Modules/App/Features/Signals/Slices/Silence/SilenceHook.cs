namespace Signals.Slices.Silence;

using Signals.Slices.Ring;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

sealed class SilenceHook(RingLog log) : BeforeHook<Rang> {
    public const string Code = "signals.silent";

    public override Task<Rang> BeforeAsync(IEnvelope<Rang> envelope) {
        log.AddHook($"silence:{envelope.Message.Bell}");
        if (envelope.Message.Bell == "silent") {
            envelope.Reject(new Error(Code, "A silent bell does not ring."));
        }
        return Task.FromResult(envelope.Message);
    }
}
