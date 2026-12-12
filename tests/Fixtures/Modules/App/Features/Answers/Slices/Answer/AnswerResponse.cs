namespace Answers.Slices.Answer;

using Umpire.Messages.Contracts;

public sealed record AnswerResponse(string Text) : IResponse;
