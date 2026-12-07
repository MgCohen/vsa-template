namespace Answers.Slices.GetItem;

using Umpire.Messages.Contracts;

public sealed record GetItemResponse(Guid Id, int Count, bool Loud) : IResponse;
