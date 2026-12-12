namespace VsaApp.Features.Shop.Slices.LogSale;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Events;
using VsaApp.Features.Shop.Slices.Sell;

sealed class LogSaleHandler : IntegrationEventHandler<Sold> {
    public override Task<Result> HandleAsync(IEnvelope<Sold> envelope) => Task.FromResult(Result.Success);
}
