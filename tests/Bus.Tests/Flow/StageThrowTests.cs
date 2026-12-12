namespace Bus.Tests.Flow.StageThrows;

using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class StageThrowTests {
    [TestCase("validator", ThrowStop.LocalRun)]
    [TestCase("before", ThrowStop.LocalRun)]
    [TestCase("validator", ThrowStop.Publish)]
    [TestCase("before", ThrowStop.Publish)]
    public async Task F5_a_throw_of_a_validator_or_a_before_hook_goes_to_the_caller_in_each_setting(string throws, ThrowStop stop) {
        await using var bus = Start(stop);

        var thrown = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Publish(new Rattle(throws)));

        Assert.That(thrown!.Message, Is.EqualTo(throws));
        Assert.That(bus.Lines, Is.Empty);
    }

    [TestCase(ThrowStop.LocalRun)]
    [TestCase(ThrowStop.Publish)]
    public async Task F5_a_throw_of_an_after_hook_ends_the_run_and_goes_to_the_caller_in_each_setting(ThrowStop stop) {
        await using var bus = Start(stop);

        var thrown = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Publish(new Rattle("after")));

        Assert.That(thrown!.Message, Is.EqualTo("after"));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "rattle:near" }));
    }

    static TestBus Start(ThrowStop stop) =>
        TestBus.Start(new StageModule(), new PipelineBuilder<Rattle>().StopOnThrow(stop).SetPriority(1), new PipelineBuilder<IRattle>());
}

public sealed class StageModule : Module;

public interface IRattle : IMessage;

public sealed record Rattle(string Throws) : IRattle;

public sealed class RattleWide(Lines lines) : Reaction<IRattle> {
    public override Task<Result> HandleAsync(IEnvelope<IRattle> envelope) {
        lines.Add("rattle:wide");
        return Task.FromResult(Result.Success);
    }
}

public sealed class RattleNear(Lines lines) : Reaction<Rattle> {
    public override Task<Result> HandleAsync(IEnvelope<Rattle> envelope) {
        lines.Add("rattle:near");
        return Task.FromResult(Result.Success);
    }
}

public sealed class RattleAfter : AfterHook<Rattle> {
    public override Task AfterAsync(IEnvelope<Rattle> envelope, IMessageResult outcome) =>
        envelope.Message.Throws == "after" ? throw new InvalidOperationException("after") : Task.CompletedTask;
}

public sealed class RattleBefore : BeforeHook<Rattle> {
    public override Task<Rattle> BeforeAsync(IEnvelope<Rattle> envelope) =>
        envelope.Message.Throws == "before" ? throw new InvalidOperationException("before") : Task.FromResult(envelope.Message);
}

public sealed class RattleCheck : Validator<Rattle> {
    public override Error? Validate(IEnvelope<Rattle> envelope) =>
        envelope.Message.Throws == "validator" ? throw new InvalidOperationException("validator") : null;
}
