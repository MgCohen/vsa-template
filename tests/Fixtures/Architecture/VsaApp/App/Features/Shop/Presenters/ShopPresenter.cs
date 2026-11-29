namespace VsaApp.Features.Shop.Presenters;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Presenters;
using VsaApp.Features.Shop.Slices.Refund;

sealed class ShopPresenter(IBus bus) : Presenter(bus) {
    static async Task Refund(IBus sender) => await sender.Publish(new RefundRequest());
}
