namespace VsaApp.Features.Shop.Slices.Refund;

using Umpire.Messages.Contracts;

public readonly record struct RefundResponse(int Amount) : IResponse;
