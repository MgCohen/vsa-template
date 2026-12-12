namespace Bus.Tests.Flow.PublishFlow;

using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class PublishFlowTests {
    [Test]
    public async Task Flow6_pipelines_run_by_priority_then_nearest_type_and_handlers_by_priority_then_type_chain() {
        await using var bus = TestBus.Start(new FlowModule(),
            new PipelineBuilder<IWide>(),
            new PipelineBuilder<IWide>().Where<IHandler, IHigh>().SetPriority(5),
            new PipelineBuilder<Ping>().Where<IHandler, IPingOnly>());

        var result = await bus.Publish(new Ping());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "high-ping", "high-wide", "ping-only", "wide-first", "ping", "wide" }));
    }

    [Test]
    public async Task F1_a_reaction_only_in_the_default_pipeline_does_not_run_when_another_pipeline_is_reached() {
        await using var bus = TestBus.Start(new FlowModule(), new PipelineBuilder<Bell>().Where<IHandler, IRinger>());

        var result = await bus.Publish(new Bell());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "ring" }));
    }

    [Test]
    public async Task F1_a_responder_only_in_the_default_pipeline_runs_after_the_reached_pipelines() {
        await using var bus = TestBus.Start(new FlowModule(), new PipelineBuilder<Toll>().Where<IHandler, ITollSeen>());

        var result = await bus.Publish(new Toll());

        Assert.That(result.Value, Is.EqualTo(7));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "seen", "respond" }));
    }

    [Test]
    public async Task F2_a_later_pipeline_sees_the_message_that_an_earlier_pipeline_changed_and_the_original_stays() {
        await using var bus = TestBus.Start(new FlowModule(),
            new PipelineBuilder<Note>(),
            new PipelineBuilder<INote>().Where<IBeforeCall, IKeepNote>());

        var result = await bus.Publish(new Note("a"));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:A:a", "later:A:a" }));
    }

    [Test]
    public async Task F2_each_pipeline_of_a_publish_gets_the_one_envelope_of_the_entry() {
        await using var bus = TestBus.Start(new FlowModule(), new PipelineBuilder<Stamp>(), new PipelineBuilder<IStamp>());

        var result = await bus.Publish(new Stamp());

        var entry = $"{result.Envelope!.Id}:0:True";
        Assert.That(bus.Lines, Is.EqualTo(new[] { $"narrow:{entry}", $"wide:{entry}" }));
    }

    [Test]
    public async Task F3_a_handler_that_publishes_runs_a_full_inner_run_inside_its_own_local_run() {
        await using var bus = TestBus.Start(new FlowModule(), new PipelineBuilder<IFlow>());

        var result = await bus.Publish(new Outer());

        Assert.That(result.Value, Is.EqualTo(5));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "outer:start", "inner:1", "inner:after", "outer:end", "outer:after" }));
    }

    [Test]
    public async Task F4_a_validator_reject_ends_the_publish_and_the_after_hooks_still_run() {
        await using var bus = TestBus.Start(new FlowModule(),
            new PipelineBuilder<Pay>().Where<IHandler, IPayLog>(),
            new PipelineBuilder<IPay>());

        var result = await bus.Publish(new Pay(0));

        Assert.That(result.Error, Is.EqualTo(new Error("pay.amount", "A payment is above 0.")));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "validate", "after:pay.amount" }));
    }
}

public sealed class FlowModule : Module;

public interface IWide : IMessage;

public interface IHigh;

public interface IPingOnly;

public sealed record Ping : IWide;

public sealed class HighPing(Lines lines) : Reaction<Ping>, IHigh {
    public override Task<Result> HandleAsync(IEnvelope<Ping> envelope) => Log.Line(lines, "high-ping");
}

public sealed class HighWide(Lines lines) : Reaction<IWide>, IHigh {
    public override Task<Result> HandleAsync(IEnvelope<IWide> envelope) => Log.Line(lines, "high-wide");
}

public sealed class PingOnly(Lines lines) : Reaction<Ping>, IPingOnly {
    public override Task<Result> HandleAsync(IEnvelope<Ping> envelope) => Log.Line(lines, "ping-only");
}

public sealed class WideFirst(Lines lines) : Reaction<IWide> {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<IWide> envelope) => Log.Line(lines, "wide-first");
}

public sealed class PingPlain(Lines lines) : Reaction<Ping> {
    public override Task<Result> HandleAsync(IEnvelope<Ping> envelope) => Log.Line(lines, "ping");
}

public sealed class Wide(Lines lines) : Reaction<IWide> {
    public override Task<Result> HandleAsync(IEnvelope<IWide> envelope) => Log.Line(lines, "wide");
}

public interface IRinger;

public sealed record Bell : IMessage;

public sealed class Ringer(Lines lines) : Reaction<Bell>, IRinger {
    public override Task<Result> HandleAsync(IEnvelope<Bell> envelope) => Log.Line(lines, "ring");
}

public sealed class DefaultBell(Lines lines) : Reaction<Bell> {
    public override Task<Result> HandleAsync(IEnvelope<Bell> envelope) => Log.Line(lines, "default");
}

public interface ITollSeen;

public sealed record Toll : IMessage<int>;

public sealed class TollSeen(Lines lines) : Reaction<Toll>, ITollSeen {
    public override Task<Result> HandleAsync(IEnvelope<Toll> envelope) => Log.Line(lines, "seen");
}

public sealed class TollResponder(Lines lines) : Responder<Toll, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<Toll> envelope) {
        lines.Add("respond");
        return Task.FromResult<Result<int>>(7);
    }
}

public interface INote : IMessage {
    string Text { get; }
}

public interface IKeepNote;

public sealed record Note(string Text) : INote;

public sealed class UpperNote : BeforeHook<Note> {
    public override Task<Note> BeforeAsync(IEnvelope<Note> envelope) =>
        Task.FromResult(envelope.Message with { Text = envelope.Message.Text.ToUpperInvariant() });
}

public sealed class FirstNote(Lines lines) : Reaction<Note> {
    public override Task<Result> HandleAsync(IEnvelope<Note> envelope) =>
        Log.Line(lines, $"first:{envelope.Message.Text}:{envelope.Original.Text}");
}

public sealed class LaterNote(Lines lines) : Reaction<INote> {
    public override Task<Result> HandleAsync(IEnvelope<INote> envelope) =>
        Log.Line(lines, $"later:{envelope.Message.Text}:{envelope.Original.Text}");
}

public interface IStamp : IMessage;

public sealed record Stamp : IStamp;

public sealed class NarrowStamp(Lines lines) : Reaction<Stamp> {
    public override Task<Result> HandleAsync(IEnvelope<Stamp> envelope) =>
        Log.Line(lines, $"narrow:{envelope.Id}:{envelope.Depth}:{envelope.Parent is null}");
}

public sealed class WideStamp(Lines lines) : Reaction<IStamp> {
    public override Task<Result> HandleAsync(IEnvelope<IStamp> envelope) =>
        Log.Line(lines, $"wide:{envelope.Id}:{envelope.Depth}:{envelope.Parent is null}");
}

public interface IFlow : IMessage;

public sealed record Outer : IMessage<int>, IFlow;

public sealed record Inner : IMessage, IFlow;

public sealed class OuterResponder(Lines lines, IBus bus) : Responder<Outer, int> {
    public override async Task<Result<int>> HandleAsync(IEnvelope<Outer> envelope) {
        lines.Add("outer:start");
        await bus.Publish(new Inner());
        lines.Add("outer:end");
        return 5;
    }
}

public sealed class InnerReaction(Lines lines) : Reaction<Inner> {
    public override Task<Result> HandleAsync(IEnvelope<Inner> envelope) => Log.Line(lines, $"inner:{envelope.Depth}");
}

public sealed class InnerAfter(Lines lines) : AfterHook<Inner> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<Inner> envelope, IMessageResult outcome) {
        lines.Add("inner:after");
        return Task.CompletedTask;
    }
}

public sealed class OuterAfter(Lines lines) : AfterHook<Outer> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<Outer> envelope, IMessageResult outcome) {
        lines.Add("outer:after");
        return Task.CompletedTask;
    }
}

public interface IPay : IMessage<string>;

public interface IPayLog;

public sealed record Pay(int Amount) : IPay;

public sealed class PayCheck(Lines lines) : Validator<Pay> {
    public override Error? Validate(IEnvelope<Pay> envelope) {
        lines.Add("validate");
        return envelope.Message.Amount <= 0 ? new Error("pay.amount", "A payment is above 0.") : null;
    }
}

public sealed class PayLog(Lines lines) : Reaction<Pay>, IPayLog {
    public override Task<Result> HandleAsync(IEnvelope<Pay> envelope) => Log.Line(lines, "log");
}

public sealed class PayResponder(Lines lines) : Responder<Pay, string> {
    public override Task<Result<string>> HandleAsync(IEnvelope<Pay> envelope) {
        lines.Add("pay");
        return Task.FromResult<Result<string>>("paid");
    }
}

public sealed class PayAfter(Lines lines) : AfterHook<Pay> {
    public override Task AfterAsync(IEnvelope<Pay> envelope, IMessageResult outcome) {
        lines.Add($"after:{outcome.Error?.Code ?? "Success"}");
        return Task.CompletedTask;
    }
}

static class Log {
    internal static Task<Result> Line(Lines lines, string line) {
        lines.Add(line);
        return Task.FromResult(Result.Success);
    }
}
