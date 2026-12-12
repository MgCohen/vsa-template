namespace Cards.Slices.PayCost;

using Cards.Domain.Shared;
using Umpire.Messages.Contracts;

public sealed record PayCostCommand(Cost Cost) : ICommand<PayCostResult>;
