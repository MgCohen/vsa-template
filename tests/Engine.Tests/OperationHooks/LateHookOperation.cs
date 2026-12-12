namespace Probes;

using Operations.Commands;
using Operations.Domain.Shared;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Commands;

public sealed record LateHookOperation : JobOperation<int>;

public sealed class LateHookOperationHandler : CommandHandler<LateHookOperation, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<LateHookOperation> envelope) => Task.FromResult<Result<int>>(1);
}

public sealed class LateThrowHook : AfterHook<IJobOperation> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<IJobOperation> envelope, IMessageResult outcome) =>
        envelope.Message is LateHookOperation
            ? throw new InvalidOperationException("The late hook fails.")
            : Task.CompletedTask;
}
