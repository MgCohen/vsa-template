namespace Greet.Slices.Greet;

using Umpire.Messages.Contracts;

public sealed record GreetRequest(
    string Name,
    int Code = 0,
    GreetStyle Style = GreetStyle.Plain,
    GreetMarks Marks = GreetMarks.None)
    : IRequest<GreetResponse>;
