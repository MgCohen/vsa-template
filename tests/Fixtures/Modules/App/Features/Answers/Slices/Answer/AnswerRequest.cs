namespace Answers.Slices.Answer;

using Umpire.Messages.Contracts;

public sealed record AnswerRequest(string? ErrorCode) : IRequest<AnswerResponse>;
