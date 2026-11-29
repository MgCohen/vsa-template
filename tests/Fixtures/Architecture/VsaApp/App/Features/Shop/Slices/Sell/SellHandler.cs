namespace VsaApp.Features.Shop.Slices.Sell;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Requests;

sealed class SellHandler(IBus bus) : RequestHandler<SellRequest, SellResponse> {
    public override async Task<Result<SellResponse>> HandleAsync(IEnvelope<SellRequest> envelope) {
        await bus.Publish(new Sold(), CancellationToken.None);
        return new SellResponse();
    }
}
