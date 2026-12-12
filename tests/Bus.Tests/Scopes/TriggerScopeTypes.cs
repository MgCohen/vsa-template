namespace Bus.Tests.Scopes.Triggers;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class TriggerModule(TriggerScope hookScope = TriggerScope.EachHandler) : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton(new HitScope(hookScope));
}

public sealed record HitScope(TriggerScope Value);

public interface IHit : IMessage;

public interface IFirst;

public sealed record Hit : IHit;

public sealed class HitC(Lines lines) : Reaction<IHit> {
    public override Task<Result> HandleAsync(IEnvelope<IHit> envelope) => Log.Line(lines, "c");
}

public sealed class HitB(Lines lines) : Reaction<Hit>, IFirst {
    public override Task<Result> HandleAsync(IEnvelope<Hit> envelope) => Log.Line(lines, "b");
}

public sealed class HitA(Lines lines) : Reaction<Hit>, IFirst {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Hit> envelope) => Log.Line(lines, "a");
}

public sealed class HitAfter(Lines lines, HitScope scope) : AfterHook<IHit> {
    public override TriggerScope? Scope => scope.Value;

    public override Task AfterAsync(IEnvelope<IHit> envelope, IMessageResult outcome) => Log.Done(lines, "hook");
}

public sealed record Strike : IMessage;

public sealed class StrikeB(Lines lines) : Reaction<Strike> {
    public override Task<Result> HandleAsync(IEnvelope<Strike> envelope) => Log.Line(lines, "b");
}

public sealed class StrikeA(Lines lines) : Reaction<Strike> {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Strike> envelope) => Log.Line(lines, "a");
}

public sealed class StrikeCheck(Lines lines) : Validator<Strike> {
    public override Error? Validate(IEnvelope<Strike> envelope) {
        lines.Add("validate");
        return null;
    }
}

public sealed class StrikeBefore(Lines lines) : BeforeHook<Strike> {
    public override Task<Strike> BeforeAsync(IEnvelope<Strike> envelope) => Log.Same(lines, "before", envelope);
}

public sealed class StrikeAfter(Lines lines) : AfterHook<Strike> {
    public override Task AfterAsync(IEnvelope<Strike> envelope, IMessageResult outcome) => Log.Done(lines, "after");
}

public interface IZap : IMessage;

public sealed record Zap : IZap;

public sealed class ZapWide(Lines lines) : Reaction<IZap> {
    public override Task<Result> HandleAsync(IEnvelope<IZap> envelope) => Log.Line(lines, "wide");
}

public sealed class ZapHandler(Lines lines) : IHandler<Zap> {
    public TriggerScope? Scope => TriggerScope.EachHandler;

    public int Priority => 0;

    public Task<Result> HandleAsync(IEnvelope<Zap> envelope) => Log.Line(lines, "zap");
}

public sealed record Mark : IMessage;

public sealed class MarkB(Lines lines) : IHandler<Mark> {
    public TriggerScope? Scope => null;

    public int Priority => 0;

    public Task<Result> HandleAsync(IEnvelope<Mark> envelope) => Log.Line(lines, "b");
}

public sealed class MarkA(Lines lines) : Reaction<Mark> {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Mark> envelope) => Log.Line(lines, "a");
}

public sealed class MarkCheck(Lines lines) : Validator<Mark> {
    public override Error? Validate(IEnvelope<Mark> envelope) {
        lines.Add("validate");
        return null;
    }
}

public sealed class MarkOfBuilder(Lines lines) : AfterHook<Mark> {
    public override Task AfterAsync(IEnvelope<Mark> envelope, IMessageResult outcome) => Log.Done(lines, "pipeline");
}

public sealed class MarkOfEachHandler(Lines lines) : AfterHook<Mark> {
    public override TriggerScope? Scope => TriggerScope.EachHandler;

    public override Task AfterAsync(IEnvelope<Mark> envelope, IMessageResult outcome) => Log.Done(lines, "each");
}

public sealed record Gate : IMessage;

public sealed class GateB(Lines lines) : Reaction<Gate> {
    public override Task<Result> HandleAsync(IEnvelope<Gate> envelope) => Log.Line(lines, "b");
}

public sealed class GateA(Lines lines) : Reaction<Gate> {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Gate> envelope) => Log.Line(lines, "a");
}

public sealed class GateOfHandler(Lines lines) : BeforeHook<Gate> {
    public override Task<Gate> BeforeAsync(IEnvelope<Gate> envelope) => Log.Same(lines, "before:handler", envelope);
}

public sealed class GateOfPipeline(Lines lines) : BeforeHook<Gate> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override int Priority => 10;

    public override Task<Gate> BeforeAsync(IEnvelope<Gate> envelope) => Log.Same(lines, "before:pipeline", envelope);
}

public sealed class GateOfPublish(Lines lines) : BeforeHook<Gate> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override int Priority => 10;

    public override Task<Gate> BeforeAsync(IEnvelope<Gate> envelope) => Log.Same(lines, "before:publish", envelope);
}

public sealed class GatePipelineCheck(Lines lines) : Validator<Gate> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Error? Validate(IEnvelope<Gate> envelope) {
        lines.Add("validate:pipeline");
        return null;
    }
}

public sealed class GatePublishCheck(Lines lines) : Validator<Gate> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Error? Validate(IEnvelope<Gate> envelope) {
        lines.Add("validate:publish");
        return null;
    }
}

public interface ITick : IMessage;

public sealed record Tick : ITick;

public sealed class TickWide(Lines lines) : BeforeHook<ITick> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task<ITick> BeforeAsync(IEnvelope<ITick> envelope) => Log.Same(lines, "wide", envelope);
}

public sealed class TickNear(Lines lines) : BeforeHook<Tick> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task<Tick> BeforeAsync(IEnvelope<Tick> envelope) => Log.Same(lines, "near", envelope);
}

public sealed class TickFirst(Lines lines) : BeforeHook<ITick> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override int Priority => 5;

    public override Task<ITick> BeforeAsync(IEnvelope<ITick> envelope) => Log.Same(lines, "p5", envelope);
}

public sealed class TickAfterAll(Lines lines) : AfterHook<ITick> {
    public override Task AfterAsync(IEnvelope<ITick> envelope, IMessageResult outcome) => Log.Done(lines, "after:wide");
}

public sealed class TickZNear(Lines lines) : AfterHook<Tick> {
    public override Task AfterAsync(IEnvelope<Tick> envelope, IMessageResult outcome) => Log.Done(lines, "after:near");
}

public sealed class TickLow(Lines lines) : Reaction<Tick> {
    public override Task<Result> HandleAsync(IEnvelope<Tick> envelope) => Log.Line(lines, "r0");
}

public sealed class TickHigh(Lines lines) : Reaction<Tick> {
    public override int Priority => 3;

    public override Task<Result> HandleAsync(IEnvelope<Tick> envelope) => Log.Line(lines, "r3");
}

public sealed record Bolt : IMessage;

public sealed class BoltOk(Lines lines) : Reaction<Bolt> {
    public override Task<Result> HandleAsync(IEnvelope<Bolt> envelope) => Log.Line(lines, "ok");
}

public sealed class BoltFail(Lines lines) : Reaction<Bolt> {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Bolt> envelope) {
        lines.Add("fail");
        return Task.FromResult<Result>(new Error("bolt.failed", "The bolt failed."));
    }
}

public sealed class BoltOfHandler(Lines lines) : AfterHook<Bolt> {
    public override Task AfterAsync(IEnvelope<Bolt> envelope, IMessageResult outcome) =>
        Log.Done(lines, $"handler:{outcome.Error?.Code ?? "Success"}");
}

public sealed class BoltOfPipeline(Lines lines) : AfterHook<Bolt> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<Bolt> envelope, IMessageResult outcome) =>
        Log.Done(lines, $"pipeline:{outcome.Error?.Code ?? "Success"}");
}

public interface IAsk : IMessage<int>;

public interface IAudit;

public sealed record Ask : IAsk;

public sealed class AskResponder : Responder<IAsk, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<IAsk> envelope) => Task.FromResult<Result<int>>(4);
}

public sealed class AskAudit : Reaction<Ask>, IAudit {
    public override Task<Result> HandleAsync(IEnvelope<Ask> envelope) =>
        Task.FromResult<Result>(new Error("audit.down", "The audit is down."));
}

public sealed class AskOfPipeline(Lines lines) : AfterHook<Ask> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<Ask> envelope, IMessageResult outcome) =>
        Log.Done(lines, $"pipeline:{outcome.Error?.Code ?? outcome.Value}");
}

public sealed class AskOfPublish(Lines lines) : AfterHook<Ask> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<Ask> envelope, IMessageResult outcome) =>
        Log.Done(lines, $"publish:{outcome.Error?.Code ?? outcome.Value}");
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
