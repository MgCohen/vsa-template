namespace Composition.Fixtures.Orphan;

using Composition.Tests.Pipeline;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class OrphanModule : Module;

public interface ICoinChange : IMessage;

public sealed record CoinSpent : ICoinChange;

public sealed class CoinAudit : AfterHook<ICoinChange> {
    public override Task AfterAsync(IEnvelope<ICoinChange> envelope, IMessageResult outcome) => Task.CompletedTask;
}

public sealed class CoinCheck : Validator<ICoinChange> {
    public override Error? Validate(IEnvelope<ICoinChange> envelope) => null;
}

public sealed class CoinCounter : ITestReaction<CoinSpent> {
    public Task<Result> HandleAsync(IEnvelope<CoinSpent> envelope) => Task.FromResult(Result.Success);
}

public interface IShelf : IMessage;
