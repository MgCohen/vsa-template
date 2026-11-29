namespace Cards.Slices.PayCost;

using Resources.Domain.Shared;
using Resources.Slices.ChangeResource;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

sealed class PayCostHandler(IBus bus)
    : CommandHandler<PayCostCommand, PayCostResult> {
    public override async Task<Result<PayCostResult>> HandleAsync(IEnvelope<PayCostCommand> envelope) {
        var cost = envelope.Message.Cost;
        var changed = await bus.Publish(new ChangeResourceCommand(new ResourceKey(cost.Resource), -cost.Amount), envelope.Cancellation);
        if (!changed.IsSuccess) {
            return changed.Error!;
        }
        if (changed.Value.Changed) {
            await bus.Publish(new CostPaid(cost), envelope.Cancellation);
        }
        return new PayCostResult(changed.Value.Changed, changed.Value.Value);
    }
}
