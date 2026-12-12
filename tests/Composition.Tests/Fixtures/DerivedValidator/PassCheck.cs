namespace Composition.Fixtures.DerivedValidator;

using Composition.Tests.Pipeline;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class DerivedValidatorModule : Module;

public abstract class GateValidator<TMessage> : Validator<TMessage> where TMessage : class;

public interface IPassing : IMessage;

public sealed record Pass : IPassing;

public sealed class PassCheck : GateValidator<Pass> {
    public override Error? Validate(IEnvelope<Pass> envelope) => null;
}

public sealed class PassCounter : ITestReaction<Pass> {
    public Task<Result> HandleAsync(IEnvelope<Pass> envelope) => Task.FromResult(Result.Success);
}
