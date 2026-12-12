namespace Composition.Tests.Bus.Settings;

using Composition.Tests.Bus.Scoped;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed record Echo(int Level) : IMessage;

public sealed class EchoUp : BeforeHook<Echo> {
    public override Task<Echo> BeforeAsync(IEnvelope<Echo> envelope) =>
        Task.FromResult(envelope.Message with { Level = envelope.Message.Level + 1 });
}

public sealed class EchoHeard(ScopeRouterTests.ScopeName name, ScopeRouterTests.Arrived arrived)
    : Composition.Tests.Pipeline.ITestReaction<Echo> {
    public Task<Result> HandleAsync(IEnvelope<Echo> envelope) {
        arrived.Add($"{name.Value}:{envelope.Message.Level}");
        return Task.FromResult(Result.Success);
    }
}

public interface IRattle : IMessage;

public sealed record Rattle(string Throws) : IRattle;

public sealed class RattleCheck : Validator<Rattle> {
    public override Error? Validate(IEnvelope<Rattle> envelope) =>
        envelope.Message.Throws == "validator" ? throw new InvalidOperationException("validator") : null;
}

public sealed class RattleHook : BeforeHook<Rattle> {
    public override Task<Rattle> BeforeAsync(IEnvelope<Rattle> envelope) =>
        envelope.Message.Throws == "hook" ? throw new InvalidOperationException("hook") : Task.FromResult(envelope.Message);
}

public sealed class RattleOk(ScopeLines lines) : LoggedReaction<Rattle>(lines, "ok");

public sealed class RattleWide(ScopeLines lines) : LoggedReaction<IRattle>(lines, "wide");

public interface IViol : IMessage;

public sealed record Viol : IViol;

public sealed class ViolA(ScopeLines lines) : LoggedReaction<Viol>(lines, "a");

public sealed class ViolWidePipe(ScopeLines lines) : AfterHook<IViol> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<IViol> envelope, IMessageResult outcome) {
        lines.Lines.Add("pipe");
        return Task.CompletedTask;
    }
}

public sealed class ViolNearPublish(ScopeLines lines) : AfterHook<Viol> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<Viol> envelope, IMessageResult outcome) {
        lines.Lines.Add("publish");
        return Task.CompletedTask;
    }
}

public sealed record Peal : ICommand<int>;

public sealed class PealResponder(ScopeLines lines) : Composition.Tests.Pipeline.ITestHandler<Peal, int> {
    public Task<Result<int>> HandleAsync(IEnvelope<Peal> envelope) {
        lines.Lines.Add("responder");
        throw new InvalidOperationException("peal");
    }
}

public sealed class PealTyped(ScopeLines lines) : AfterHook<Peal, int> {
    public override Task AfterAsync(IEnvelope<Peal> envelope, Result<int> outcome) {
        lines.Lines.Add($"typed:{outcome.Error?.Code}");
        return Task.CompletedTask;
    }
}
