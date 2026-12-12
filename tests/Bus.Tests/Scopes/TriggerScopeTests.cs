namespace Bus.Tests.Scopes.Triggers;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class TriggerScopeTests {
    static readonly object[] hookScopes = [
        new object[] { TriggerScope.EachHandler, new[] { "a", "hook", "b", "hook", "c", "hook" } },
        new object[] { TriggerScope.EachPipeline, new[] { "a", "b", "hook", "c", "hook" } },
        new object[] { TriggerScope.EachPublish, new[] { "a", "b", "c", "hook" } },
    ];

    [TestCaseSource(nameof(hookScopes))]
    public async Task T1_an_after_hook_runs_by_its_trigger_scope(TriggerScope scope, string[] expected) {
        await using var bus = TestBus.Start(new TriggerModule(scope),
            new PipelineBuilder<Hit>().Where<IHandler, IFirst>(),
            new PipelineBuilder<IHit>());

        var result = await bus.Publish(new Hit());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(expected));
    }

    [Test]
    public async Task T2_a_validator_and_a_hook_with_no_scope_run_around_each_handler() {
        await using var bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Strike>());

        var result = await bus.Publish(new Strike());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "validate", "a", "after", "validate", "b", "after" }));
    }

    [Test]
    public async Task T3_a_handler_runs_one_time_in_its_nearest_pipeline_whatever_scope_it_gives() {
        await using var bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Zap>(), new PipelineBuilder<IZap>());

        var result = await bus.Publish(new Zap());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "zap", "wide" }));
    }

    [Test]
    public async Task T4_the_scope_of_a_behaviour_wins_over_the_scope_of_the_builder() {
        await using var bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Mark>().Scope(TriggerScope.EachPipeline));

        var result = await bus.Publish(new Mark());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "a", "each", "b", "each", "pipeline" }));
    }

    [Test]
    public async Task T5_a_validator_with_a_wide_scope_runs_before_a_before_hook_of_the_same_scope() {
        await using var bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Gate>());

        var result = await bus.Publish(new Gate());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "validate", "before:pipeline", "before:handler", "handle" }));
    }

    [Test]
    public async Task T6_behaviours_run_by_priority_and_with_one_priority_by_the_type_chain() {
        await using var bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Tick>());

        var result = await bus.Publish(new Tick());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "p5", "near", "wide", "r3", "r0" }));
    }

    [Test]
    public async Task T7_an_after_hook_gets_the_outcome_of_its_local_run() {
        await using var bus = TestBus.Start(new TriggerModule(),
            new PipelineBuilder<Ask>().Where<IHandler, IAudit>(),
            new PipelineBuilder<IAsk>());

        var result = await bus.Publish(new Ask());

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "after:audit.down", "after:4" }));
    }
}

public sealed class TriggerModule(TriggerScope hookScope = TriggerScope.EachHandler) : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton(new HitScope(hookScope));
}

public sealed record HitScope(TriggerScope Value);

public interface IHit : IMessage;

public interface IFirst;

public sealed record Hit : IHit;

public sealed class HitA(Lines lines) : Reaction<Hit>, IFirst {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Hit> envelope) => Log.Line(lines, "a");
}

public sealed class HitB(Lines lines) : Reaction<Hit>, IFirst {
    public override Task<Result> HandleAsync(IEnvelope<Hit> envelope) => Log.Line(lines, "b");
}

public sealed class HitC(Lines lines) : Reaction<IHit> {
    public override Task<Result> HandleAsync(IEnvelope<IHit> envelope) => Log.Line(lines, "c");
}

public sealed class HitAfter(Lines lines, HitScope scope) : AfterHook<IHit> {
    public override TriggerScope? Scope => scope.Value;

    public override Task AfterAsync(IEnvelope<IHit> envelope, IMessageResult outcome) => Log.Done(lines, "hook");
}

public sealed record Strike : IMessage;

public sealed class StrikeA(Lines lines) : Reaction<Strike> {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Strike> envelope) => Log.Line(lines, "a");
}

public sealed class StrikeB(Lines lines) : Reaction<Strike> {
    public override Task<Result> HandleAsync(IEnvelope<Strike> envelope) => Log.Line(lines, "b");
}

public sealed class StrikeCheck(Lines lines) : Validator<Strike> {
    public override Error? Validate(IEnvelope<Strike> envelope) {
        lines.Add("validate");
        return null;
    }
}

public sealed class StrikeAfter(Lines lines) : AfterHook<Strike> {
    public override Task AfterAsync(IEnvelope<Strike> envelope, IMessageResult outcome) => Log.Done(lines, "after");
}

public interface IZap : IMessage;

public sealed record Zap : IZap;

public sealed class ZapHandler(Lines lines) : IHandler<Zap> {
    public TriggerScope? Scope => TriggerScope.EachHandler;

    public int Priority => 0;

    public Task<Result> HandleAsync(IEnvelope<Zap> envelope) => Log.Line(lines, "zap");
}

public sealed class ZapWide(Lines lines) : Reaction<IZap> {
    public override Task<Result> HandleAsync(IEnvelope<IZap> envelope) => Log.Line(lines, "wide");
}

public sealed record Mark : IMessage;

public sealed class MarkA(Lines lines) : Reaction<Mark> {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Mark> envelope) => Log.Line(lines, "a");
}

public sealed class MarkB(Lines lines) : Reaction<Mark> {
    public override Task<Result> HandleAsync(IEnvelope<Mark> envelope) => Log.Line(lines, "b");
}

public sealed class MarkOfBuilder(Lines lines) : AfterHook<Mark> {
    public override Task AfterAsync(IEnvelope<Mark> envelope, IMessageResult outcome) => Log.Done(lines, "pipeline");
}

public sealed class MarkOfEachHandler(Lines lines) : AfterHook<Mark> {
    public override TriggerScope? Scope => TriggerScope.EachHandler;

    public override Task AfterAsync(IEnvelope<Mark> envelope, IMessageResult outcome) => Log.Done(lines, "each");
}

public sealed record Gate : IMessage;

public sealed class GateCheck(Lines lines) : Validator<Gate> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Error? Validate(IEnvelope<Gate> envelope) {
        lines.Add("validate");
        return null;
    }
}

public sealed class GateOfPipeline(Lines lines) : BeforeHook<Gate> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override int Priority => 10;

    public override Task<Gate> BeforeAsync(IEnvelope<Gate> envelope) => Log.Same(lines, "before:pipeline", envelope);
}

public sealed class GateOfHandler(Lines lines) : BeforeHook<Gate> {
    public override Task<Gate> BeforeAsync(IEnvelope<Gate> envelope) => Log.Same(lines, "before:handler", envelope);
}

public sealed class GateReaction(Lines lines) : Reaction<Gate> {
    public override Task<Result> HandleAsync(IEnvelope<Gate> envelope) => Log.Line(lines, "handle");
}

public interface ITick : IMessage;

public sealed record Tick : ITick;

public sealed class TickFirst(Lines lines) : BeforeHook<ITick> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override int Priority => 5;

    public override Task<ITick> BeforeAsync(IEnvelope<ITick> envelope) => Log.Same(lines, "p5", envelope);
}

public sealed class TickNear(Lines lines) : BeforeHook<Tick> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task<Tick> BeforeAsync(IEnvelope<Tick> envelope) => Log.Same(lines, "near", envelope);
}

public sealed class TickWide(Lines lines) : BeforeHook<ITick> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task<ITick> BeforeAsync(IEnvelope<ITick> envelope) => Log.Same(lines, "wide", envelope);
}

public sealed class TickHigh(Lines lines) : Reaction<Tick> {
    public override int Priority => 3;

    public override Task<Result> HandleAsync(IEnvelope<Tick> envelope) => Log.Line(lines, "r3");
}

public sealed class TickLow(Lines lines) : Reaction<Tick> {
    public override Task<Result> HandleAsync(IEnvelope<Tick> envelope) => Log.Line(lines, "r0");
}

public interface IAsk : IMessage<int>;

public interface IAudit;

public sealed record Ask : IAsk;

public sealed class AskAudit : Reaction<Ask>, IAudit {
    public override Task<Result> HandleAsync(IEnvelope<Ask> envelope) =>
        Task.FromResult<Result>(new Error("audit.down", "The audit is down."));
}

public sealed class AskResponder : Responder<IAsk, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<IAsk> envelope) => Task.FromResult<Result<int>>(4);
}

public sealed class AskAfter(Lines lines) : AfterHook<Ask> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<Ask> envelope, IMessageResult outcome) =>
        Log.Done(lines, $"after:{outcome.Error?.Code ?? outcome.Value}");
}

static class Log {
    internal static Task<Result> Line(Lines lines, string line) {
        lines.Add(line);
        return Task.FromResult(Result.Success);
    }

    internal static Task Done(Lines lines, string line) {
        lines.Add(line);
        return Task.CompletedTask;
    }

    internal static Task<TMessage> Same<TMessage>(Lines lines, string line, IEnvelope<TMessage> envelope) where TMessage : class {
        lines.Add(line);
        return Task.FromResult(envelope.Message);
    }
}
