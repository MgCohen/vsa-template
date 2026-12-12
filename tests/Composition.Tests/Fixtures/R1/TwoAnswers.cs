namespace Composition.Fixtures.R1;

using Umpire.Kernels;
using Umpire.Messages.Contracts;

public sealed class R1Module : Module;

public interface ILeftAnswer : IMessage<int>;

public interface IRightAnswer : IMessage<string>;

public sealed record TwoAnswers : ILeftAnswer, IRightAnswer;
