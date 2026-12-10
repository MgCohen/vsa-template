namespace Cards.Slices.PayCost;

using Cards.Domain.Shared;
using Umpire.Vsa.Commands;

public sealed record PayCostCommand(Cost Cost) : ICommand<PayCostResult>;
