namespace Answers.Slices.ListAll;

using Umpire.Messages.Contracts;

public sealed record ListAllResponse(int Count) : IResponse;
