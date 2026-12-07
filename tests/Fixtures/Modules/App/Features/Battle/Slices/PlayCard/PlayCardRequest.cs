namespace Battle.Slices.PlayCard;

using Umpire.Messages.Contracts;

public sealed record PlayCardRequest(int Mana) : IRequest<PlayCardResponse>;
