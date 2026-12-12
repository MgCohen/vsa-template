namespace Composition.Tests.Bus.Scoped;

using Composition.Tests.Pipeline;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public interface IWideMark;

public interface ILyre : IMessage;

public sealed record Lyre : ILyre;

public sealed class LyreA(ScopeLines lines) : LoggedReaction<Lyre>(lines, "a");

public sealed class LyreB(ScopeLines lines) : LoggedReaction<ILyre>(lines, "b");

public sealed class LyreWide(ScopeLines lines) : AfterHook<ILyre>, IWideMark {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<ILyre> envelope, IMessageResult outcome) {
        lines.Lines.Add("wide");
        return Task.CompletedTask;
    }
}

public sealed class LyreNear(ScopeLines lines) : AfterHook<Lyre> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<Lyre> envelope, IMessageResult outcome) {
        lines.Lines.Add("near");
        return Task.CompletedTask;
    }
}

public sealed record Hum : ICommand<Unit>;

public sealed class HumFails(ScopeLines lines) : LoggedFailure<Hum>(lines, "fail", "hum.fail");

public sealed class HumResponder(ScopeLines lines) : ITestHandler<Hum, Unit> {
    public Task<Result<Unit>> HandleAsync(IEnvelope<Hum> envelope) {
        lines.Lines.Add("responder");
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }
}

public sealed class HumOk(ScopeLines lines) : LoggedReaction<Hum>(lines, "ok");

public sealed class HumPipe(ScopeLines lines) : AfterHook<Hum, Unit> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<Hum> envelope, Result<Unit> outcome) {
        lines.Lines.Add($"pipe:{(outcome.IsSuccess ? "Success" : outcome.Error!.Code)}");
        return Task.CompletedTask;
    }
}

public sealed class HumPublish(ScopeLines lines) : AfterHook<Hum, Unit> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<Hum> envelope, Result<Unit> outcome) {
        lines.Lines.Add($"publish:{(outcome.IsSuccess ? "Success" : outcome.Error!.Code)}");
        return Task.CompletedTask;
    }
}

public sealed class HumTyped(ScopeLines lines) : AfterHook<Hum, Unit> {
    public override Task AfterAsync(IEnvelope<Hum> envelope, Result<Unit> outcome) {
        lines.Lines.Add($"typed:{(outcome.IsSuccess ? "Success" : outcome.Error!.Code)}");
        return Task.CompletedTask;
    }
}

public sealed record Bow : IMessage;

public sealed class BowOk(ScopeLines lines) : LoggedReaction<Bow>(lines, "ok");

public sealed class BowPipe(ScopeLines lines) : BeforeHook<Bow> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task<Bow> BeforeAsync(IEnvelope<Bow> envelope) {
        lines.Lines.Add("pipe:0");
        return Task.FromResult(envelope.Message);
    }
}

public sealed class BowPublish(ScopeLines lines) : BeforeHook<Bow> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override int Priority => 5;

    public override Task<Bow> BeforeAsync(IEnvelope<Bow> envelope) {
        lines.Lines.Add("publish:5");
        return Task.FromResult(envelope.Message);
    }
}

public sealed record Knell : IMessage;

public sealed class KnellOk(ScopeLines lines) : LoggedReaction<Knell>(lines, "ok");

public sealed class KnellCheck(ScopeLines lines) : Validator<Knell> {
    public override Error? Validate(IEnvelope<Knell> envelope) {
        lines.Lines.Add("check");
        return null;
    }
}

public sealed class KnellLow(ScopeLines lines) : BeforeHook<Knell> {
    public override Task<Knell> BeforeAsync(IEnvelope<Knell> envelope) {
        lines.Lines.Add("before:0");
        return Task.FromResult(envelope.Message);
    }
}

public sealed class KnellHigh(ScopeLines lines) : BeforeHook<Knell> {
    public override int Priority => 5;

    public override Task<Knell> BeforeAsync(IEnvelope<Knell> envelope) {
        lines.Lines.Add("before:5");
        return Task.FromResult(envelope.Message);
    }
}

public sealed class KnellLate(ScopeLines lines) : AfterHook<Knell> {
    public override Task AfterAsync(IEnvelope<Knell> envelope, IMessageResult outcome) {
        lines.Lines.Add("after:0");
        return Task.CompletedTask;
    }
}

public sealed class KnellEarly(ScopeLines lines) : AfterHook<Knell> {
    public override int Priority => 5;

    public override Task AfterAsync(IEnvelope<Knell> envelope, IMessageResult outcome) {
        lines.Lines.Add("after:5");
        return Task.CompletedTask;
    }
}
