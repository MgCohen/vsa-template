namespace Answers.Slices.ListAll;

using Umpire.Messages.Contracts;

public sealed record ListAllRequest : IRequest<ListAllResponse> {
    public static Effect Effect => Effect.Read;
}
