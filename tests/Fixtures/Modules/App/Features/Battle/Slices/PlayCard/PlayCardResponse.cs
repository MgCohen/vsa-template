namespace Battle.Slices.PlayCard;

using Umpire.Messages.Contracts;

public sealed record PlayCardResponse(bool Played, int ManaLeft) : IResponse;
