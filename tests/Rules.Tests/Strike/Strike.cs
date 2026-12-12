namespace Rules.Tests.Strike;

using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Commands;

public sealed record StrikeCommand(int Damage) : ICommand<int>;

public sealed class StrikeModule : Module;

public sealed class StrikeHandler : CommandHandler<StrikeCommand, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<StrikeCommand> envelope) =>
        Task.FromResult<Result<int>>(envelope.Message.Damage);
}

public sealed class ArmorHook : BeforeHook<StrikeCommand> {
    public override Task<StrikeCommand> BeforeAsync(IEnvelope<StrikeCommand> envelope) =>
        Task.FromResult(envelope.Message with { Damage = Math.Max(0, envelope.Message.Damage - 1) });
}

public sealed class StrikeValidator : Validator<StrikeCommand> {
    public override Error? Validate(IEnvelope<StrikeCommand> envelope) =>
        envelope.Message.Damage < 0 ? new Error("strike.negative", "A strike has no negative damage.") : null;
}
