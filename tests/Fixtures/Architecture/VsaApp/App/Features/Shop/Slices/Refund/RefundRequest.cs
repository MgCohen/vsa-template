namespace VsaApp.Features.Shop.Slices.Refund;

using Umpire.Messages.Contracts;

public sealed record RefundRequest : IRequest<RefundResponse> {
    public static Effect Effect => Effect.Read;
}
