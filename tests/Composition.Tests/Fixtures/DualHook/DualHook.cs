namespace Composition.Fixtures.DualHook;

using Composition.Tests.Pipeline;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class DualHookModule : Module;

public interface IDualMark;

public interface IDual : IMessage;

public sealed record Dual : IDual;

public sealed class DualSeen : ITestReaction<Dual> {
    public Task<Result> HandleAsync(IEnvelope<Dual> envelope) => Task.FromResult(Result.Success);
}

public sealed class DualHook : AfterHook<IDual>, IBeforeCall {
    public Task<object> CallAsync(Envelope envelope) => Task.FromResult(envelope.Message);

    public override Task AfterAsync(IEnvelope<IDual> envelope, IMessageResult outcome) => Task.CompletedTask;
}
