namespace Composition.Tests.Bus.Scoped;

using Composition.Tests.Pipeline;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public interface ILuteMark;

public interface ILute : IMessage;

public sealed record Lute : ILute;

public sealed class LuteA(ScopeLines lines) : LoggedReaction<Lute>(lines, "a");

public sealed class LuteB(ScopeLines lines) : LoggedReaction<ILute>(lines, "b");

public sealed class LuteCheck(ScopeLines lines) : Validator<Lute> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Error? Validate(IEnvelope<Lute> envelope) {
        lines.Lines.Add("check");
        return null;
    }
}

public sealed class LuteEnter(ScopeLines lines) : BeforeHook<Lute> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task<Lute> BeforeAsync(IEnvelope<Lute> envelope) {
        lines.Lines.Add("enter");
        return Task.FromResult(envelope.Message);
    }
}

public sealed class LuteOnce(ScopeLines lines) : AfterHook<Lute> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<Lute> envelope, IMessageResult outcome) {
        lines.Lines.Add($"once:{OutcomeText.Of(outcome)}");
        return Task.CompletedTask;
    }
}

public sealed record Harp : IMessage;

public sealed class HarpFails(ScopeLines lines) : LoggedFailure<Harp>(lines, "fail", "harp.fail");

public sealed class HarpOk(ScopeLines lines) : LoggedReaction<Harp>(lines, "ok");

public sealed class HarpEach(ScopeLines lines) : AfterHook<Harp> {
    public override Task AfterAsync(IEnvelope<Harp> envelope, IMessageResult outcome) {
        lines.Lines.Add($"each:{OutcomeText.Of(outcome)}");
        return Task.CompletedTask;
    }
}

public sealed class HarpPipe(ScopeLines lines) : AfterHook<Harp> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<Harp> envelope, IMessageResult outcome) {
        lines.Lines.Add($"pipe:{OutcomeText.Of(outcome)}");
        return Task.CompletedTask;
    }
}

public sealed class HarpPublish(ScopeLines lines) : AfterHook<Harp> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<Harp> envelope, IMessageResult outcome) {
        lines.Lines.Add($"publish:{OutcomeText.Of(outcome)}");
        return Task.CompletedTask;
    }
}

public sealed record Strum : ICommand<int>;

public sealed class StrumFails(ScopeLines lines) : LoggedFailure<Strum>(lines, "fail", "strum.fail");

public sealed class StrumOk(ScopeLines lines) : LoggedReaction<Strum>(lines, "ok");

public sealed class StrumResponder(ScopeLines lines) : ITestHandler<Strum, int> {
    public Task<Result<int>> HandleAsync(IEnvelope<Strum> envelope) {
        lines.Lines.Add("responder");
        return Task.FromResult<Result<int>>(4);
    }
}

public sealed class StrumTyped(ScopeLines lines) : AfterHook<Strum, int> {
    public override int Priority => 1;

    public override Task AfterAsync(IEnvelope<Strum> envelope, Result<int> outcome) {
        lines.Lines.Add($"typed:{(outcome.IsSuccess ? outcome.Value.ToString() : outcome.Error!.Code)}");
        return Task.CompletedTask;
    }
}

public sealed class StrumUntyped(ScopeLines lines) : AfterHook<Strum> {
    public override Task AfterAsync(IEnvelope<Strum> envelope, IMessageResult outcome) {
        lines.Lines.Add($"untyped:{OutcomeText.Of(outcome)}");
        return Task.CompletedTask;
    }
}

public sealed record Pluck : ICommand<int>;

public sealed class PluckResponder(ScopeLines lines) : ITestHandler<Pluck, int> {
    public Task<Result<int>> HandleAsync(IEnvelope<Pluck> envelope) {
        lines.Lines.Add("responder");
        return Task.FromResult<Result<int>>(2);
    }
}

public sealed class PluckEnd(ScopeLines lines) : BeforeHook<Pluck> {
    public override Task<Pluck> BeforeAsync(IEnvelope<Pluck> envelope) {
        lines.Lines.Add("end");
        ((Envelope)envelope).EndRun();
        return Task.FromResult(envelope.Message);
    }
}

public sealed class PluckTyped(ScopeLines lines) : AfterHook<Pluck, int> {
    public override Task AfterAsync(IEnvelope<Pluck> envelope, Result<int> outcome) {
        lines.Lines.Add("typed");
        return Task.CompletedTask;
    }
}

public sealed record TuneResponse(string Text) : IResponse;

public sealed record Tune(string Text) : IRequest<TuneResponse>;

public sealed class TuneHandler(ScopeLines lines) : ITestHandler<Tune, TuneResponse> {
    public Task<Result<TuneResponse>> HandleAsync(IEnvelope<Tune> envelope) {
        lines.Lines.Add("tune");
        return Task.FromResult<Result<TuneResponse>>(new TuneResponse(envelope.Message.Text));
    }
}

public sealed class TuneCheck(ScopeLines lines) : Validator<Tune> {
    public override Error? Validate(IEnvelope<Tune> envelope) {
        lines.Lines.Add("check");
        return null;
    }
}

public sealed class TuneAfter(ScopeLines lines) : AfterHook<Tune, TuneResponse> {
    public override Task AfterAsync(IEnvelope<Tune> envelope, Result<TuneResponse> outcome) {
        lines.Lines.Add($"after:{outcome.Value?.Text}");
        return Task.CompletedTask;
    }
}

public interface IOpenTune : IMessage;

public sealed record Chord : IOpenTune;

public sealed class ChordA(ScopeLines lines) : LoggedReaction<Chord>(lines, "a");

public sealed class ChordB(ScopeLines lines) : LoggedReaction<Chord>(lines, "b");

public sealed class OpenTuneAfter<T>(ScopeLines lines) : AfterHook<T> where T : class, IOpenTune {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<T> envelope, IMessageResult outcome) {
        lines.Lines.Add($"open:{typeof(T).Name}");
        return Task.CompletedTask;
    }
}

public sealed record Snap : IMessage;

public sealed class SnapA(ScopeLines lines) : LoggedReaction<Snap>(lines, "a");

public sealed class SnapB(ScopeLines lines) : LoggedReaction<Snap>(lines, "b");

public sealed class SnapThrows(ScopeLines lines) : AfterHook<Snap> {
    public override Task AfterAsync(IEnvelope<Snap> envelope, IMessageResult outcome) {
        lines.Lines.Add("after");
        throw new InvalidOperationException("snap");
    }
}

public sealed class Unregistered;

public sealed record Crack : IMessage;

public sealed class CrackA(ScopeLines lines) : LoggedReaction<Crack>(lines, "a");

public sealed class CrackCheck(Unregistered unregistered) : Validator<Crack> {
    public override Error? Validate(IEnvelope<Crack> envelope) => unregistered is null ? null : null;
}

public sealed class CrackAfter(ScopeLines lines) : AfterHook<Crack> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<Crack> envelope, IMessageResult outcome) {
        lines.Lines.Add($"after:{OutcomeText.Of(outcome)}");
        return Task.CompletedTask;
    }
}

public sealed record Zither : IMessage;

public sealed class ZitherZ(ScopeLines lines) : LoggedReaction<Zither>(lines, "z");

public sealed class ZitherA(ScopeLines lines) : LoggedReaction<Zither>(lines, "a");

public interface IMuted : ICommand<Unit>;

public sealed record Mute : IMuted;

public sealed class SwallowRunner : IRunner {
    public async Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
        try {
            await run(envelope);
        } catch (InvalidOperationException) {
            return;
        }
    }
}

public sealed class MuteFault(ScopeLines lines) : BeforeStep {
    public override Task<object> BeforeAsync(Envelope envelope) {
        lines.Lines.Add("fault");
        throw new InvalidOperationException("mute");
    }
}

public sealed class MuteReaction(ScopeLines lines) : LoggedReaction<Mute>(lines, "reaction");

public sealed class MuteResponder(ScopeLines lines) : ITestHandler<Mute, Unit> {
    public Task<Result<Unit>> HandleAsync(IEnvelope<Mute> envelope) {
        lines.Lines.Add("responder");
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }
}

public interface IToll : IMessage;

public sealed record Toll : IToll;

public sealed class TollFirst(ScopeLines lines) : LoggedReaction<Toll>(lines, "first");

public sealed class TollSecond(ScopeLines lines) : LoggedReaction<Toll>(lines, "second");

public sealed class TollWide(ScopeLines lines) : LoggedReaction<IToll>(lines, "wide");
