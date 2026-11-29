namespace Battle.Slices.PlayCard;

using Cards.Domain.Shared;
using Cards.Slices.PayCost;
using Resources.Domain.Shared;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;

sealed class PlayCardHandler(IBus bus) : RequestHandler<PlayCardRequest, PlayCardResponse> {
    public override async Task<Result<PlayCardResponse>> HandleAsync(IEnvelope<PlayCardRequest> envelope) {
        var cost = new Cost(ResourceKeys.Mana.Name, envelope.Message.Mana);
        var paid = await bus.Publish(new PayCostCommand(cost), envelope.Cancellation);
        return paid.IsSuccess ? new PlayCardResponse(paid.Value.Paid, paid.Value.Left) : paid.Error!;
    }
}
