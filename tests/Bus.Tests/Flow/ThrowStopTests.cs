namespace Bus.Tests.Flow.ThrowStops;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class ThrowStopTests {
    [TestCase(true)]
    [TestCase(false)]
    public async Task F5_Handler_puts_the_throw_of_a_reaction_in_the_pipeline_result_and_the_next_handler_runs(bool onBus) {
        await using var bus = Start(ThrowStop.Handler, onBus);

        var result = await bus.Publish(new Blast());

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:after", "first:outcome:BreakFirst failed: first broke", "respond" }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task F5_LocalRun_stops_the_pipeline_of_a_reaction_throw_and_a_responder_in_another_pipeline_gives_the_value(bool onBus) {
        await using var bus = Start(ThrowStop.LocalRun, onBus);

        var result = await bus.Publish(new Blast());

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:outcome:BreakFirst failed: first broke", "respond" }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task F5_Publish_stops_the_publish_at_a_reaction_throw_and_the_throw_goes_to_the_caller(bool onBus) {
        await using var bus = Start(ThrowStop.Publish, onBus);

        var thrown = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Publish(new Blast()));

        Assert.That(thrown!.Message, Is.EqualTo("first broke"));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:outcome:first broke" }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task F5_LocalRun_stops_the_pipeline_of_a_responder_throw_and_the_publish_gives_the_error(bool onBus) {
        await using var bus = TestBus.Start(
            [new ThrowModule()],
            services => StopOnBus(services, ThrowStop.LocalRun, onBus),
            Pipeline<IFirst>(onBus ? null : ThrowStop.LocalRun).SetPriority(1),
            Pipeline<IBroken>(onBus ? null : ThrowStop.LocalRun));

        var result = await bus.Publish(new Crack());

        Assert.That(result.Error, Is.EqualTo(new Error("Fault", "BreakResponder failed: responder broke")));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "crack:seen" }));
    }

    [Test]
    public async Task F5_the_setting_of_a_pipeline_wins_over_the_setting_of_the_bus() {
        await using var bus = TestBus.Start(
            [new ThrowModule()],
            services => services.StopOnThrow(ThrowStop.Publish),
            Pipeline<IFirst>(ThrowStop.Handler).SetPriority(1),
            Pipeline<ISecond>(null));

        var result = await bus.Publish(new Blast());

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:after", "first:outcome:BreakFirst failed: first broke", "respond" }));
    }

    static TestBus Start(ThrowStop stop, bool onBus) =>
        TestBus.Start(
            [new ThrowModule()],
            services => StopOnBus(services, stop, onBus),
            Pipeline<IFirst>(onBus ? null : stop).SetPriority(1),
            Pipeline<ISecond>(onBus ? null : stop));

    static void StopOnBus(IServiceCollection services, ThrowStop stop, bool onBus) {
        if (onBus) {
            services.StopOnThrow(stop);
        }
    }

    static PipelineBuilder Pipeline<TMarker>(ThrowStop? stop) where TMarker : class {
        var pipeline = new PipelineBuilder<IBlast>().Where<IBehaviour, TMarker>();
        return stop is { } setting ? pipeline.StopOnThrow(setting) : pipeline;
    }
}

public sealed class ThrowModule : Module;

public interface IFirst;

public interface ISecond;

public interface IBroken;

public interface IBlast : IMessage;

public sealed record Blast : IBlast, IMessage<int>;

public sealed record Crack : IBlast, IMessage<int>;

public sealed class AnswerBlast(Lines lines) : Responder<Blast, int>, ISecond {
    public override Task<Result<int>> HandleAsync(IEnvelope<Blast> envelope) {
        lines.Add("respond");
        return Task.FromResult<Result<int>>(4);
    }
}

public sealed class AfterFirst(Lines lines) : Reaction<Blast>, IFirst {
    public override Task<Result> HandleAsync(IEnvelope<Blast> envelope) {
        lines.Add("first:after");
        return Task.FromResult(Result.Success);
    }
}

public sealed class BreakFirst : Reaction<Blast>, IFirst {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Blast> envelope) =>
        throw new InvalidOperationException("first broke");
}

public sealed class SeeCrack(Lines lines) : Reaction<Crack>, IFirst {
    public override Task<Result> HandleAsync(IEnvelope<Crack> envelope) {
        lines.Add("crack:seen");
        return Task.FromResult(Result.Success);
    }
}

public sealed class BreakResponder : Responder<Crack, int>, IBroken {
    public override Task<Result<int>> HandleAsync(IEnvelope<Crack> envelope) =>
        throw new InvalidOperationException("responder broke");
}

public sealed class AfterBreak(Lines lines) : Reaction<Crack>, IBroken {
    public override int Priority => -1;

    public override Task<Result> HandleAsync(IEnvelope<Crack> envelope) {
        lines.Add("crack:after");
        return Task.FromResult(Result.Success);
    }
}

public sealed class FirstOutcome(Lines lines) : AfterHook<Blast>, IFirst {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<Blast> envelope, IMessageResult outcome) {
        lines.Add($"first:outcome:{outcome.Error?.Message ?? "ok"}");
        return Task.CompletedTask;
    }
}
