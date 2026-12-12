namespace Bus.Tests.Flow.DefaultPipeline;

using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class DefaultPipelineTests {
    [Test]
    public async Task G5_validators_and_hooks_run_for_a_message_that_reaches_only_the_default_pipeline() {
        await using var bus = TestBus.Start(new DefaultModule());

        var result = await bus.Publish(new Lone());

        Assert.That(result.Value, Is.EqualTo(3));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "validate", "before", "lone:respond", "after", "pipeline:after", "publish:after" }));
    }

    [Test]
    public async Task F1_validators_and_hooks_run_again_around_a_responder_of_the_default_pipeline_when_a_pipeline_is_reached() {
        await using var bus = TestBus.Start(new DefaultModule(), new PipelineBuilder<Pair>().Where<IHandler, IReact>());

        var result = await bus.Publish(new Pair());

        Assert.That(result.Value, Is.EqualTo(6));
        Assert.That(bus.Lines, Is.EqualTo(new[] {
            "validate", "before", "pair:react:high", "after",
            "validate", "before", "pair:react", "after",
            "pipeline:after",
            "validate", "before", "pair:respond", "after",
            "pipeline:after",
            "publish:after",
        }));
    }

    [Test]
    public async Task F1_a_responder_only_in_the_default_pipeline_runs_after_a_reached_pipeline_with_a_negative_priority() {
        await using var bus = TestBus.Start(new DefaultModule(), new PipelineBuilder<Fare>().Where<IHandler, IFareSeen>().SetPriority(-1));

        var result = await bus.Publish(new Fare());

        Assert.That(result.Value, Is.EqualTo(9));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "fare:seen", "fare:respond" }));
    }
}

public sealed class DefaultModule : Module;

public interface IReact;

public interface IFareSeen;

public interface IDefaultCase : IMessage;

public sealed record Lone : IDefaultCase, IMessage<int>;

public sealed record Pair : IDefaultCase, IMessage<int>;

public sealed class AfterEachHandler(Lines lines) : AfterHook<IDefaultCase> {
    public override Task AfterAsync(IEnvelope<IDefaultCase> envelope, IMessageResult outcome) {
        lines.Add("after");
        return Task.CompletedTask;
    }
}

public sealed class AfterEachPipeline(Lines lines) : AfterHook<IDefaultCase> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<IDefaultCase> envelope, IMessageResult outcome) {
        lines.Add("pipeline:after");
        return Task.CompletedTask;
    }
}

public sealed class AfterPublish(Lines lines) : AfterHook<IDefaultCase> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<IDefaultCase> envelope, IMessageResult outcome) {
        lines.Add("publish:after");
        return Task.CompletedTask;
    }
}

public sealed class BeforeEachHandler(Lines lines) : BeforeHook<IDefaultCase> {
    public override Task<IDefaultCase> BeforeAsync(IEnvelope<IDefaultCase> envelope) {
        lines.Add("before");
        return Task.FromResult(envelope.Message);
    }
}

public sealed class CheckEachHandler(Lines lines) : Validator<IDefaultCase> {
    public override Error? Validate(IEnvelope<IDefaultCase> envelope) {
        lines.Add("validate");
        return null;
    }
}

public sealed class RespondPair(Lines lines) : Responder<Pair, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<Pair> envelope) {
        lines.Add("pair:respond");
        return Task.FromResult<Result<int>>(6);
    }
}

public sealed class ReactPair(Lines lines) : Reaction<Pair>, IReact {
    public override Task<Result> HandleAsync(IEnvelope<Pair> envelope) {
        lines.Add("pair:react");
        return Task.FromResult(Result.Success);
    }
}

public sealed class ReactPairHigh(Lines lines) : Reaction<Pair>, IReact {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Pair> envelope) {
        lines.Add("pair:react:high");
        return Task.FromResult(Result.Success);
    }
}

public sealed class RespondLone(Lines lines) : Responder<Lone, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<Lone> envelope) {
        lines.Add("lone:respond");
        return Task.FromResult<Result<int>>(3);
    }
}

public sealed record Fare : IMessage<int>;

public sealed class FareResponder(Lines lines) : Responder<Fare, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<Fare> envelope) {
        lines.Add("fare:respond");
        return Task.FromResult<Result<int>>(9);
    }
}

public sealed class FareSeen(Lines lines) : Reaction<Fare>, IFareSeen {
    public override Task<Result> HandleAsync(IEnvelope<Fare> envelope) {
        lines.Add("fare:seen");
        return Task.FromResult(Result.Success);
    }
}
