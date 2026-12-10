namespace Cards.Slices.PayCost;

using Cards.Domain.Shared;
using Umpire.Vsa.Events;

public sealed record CostPaid(Cost Cost) : IntegrationEvent;
