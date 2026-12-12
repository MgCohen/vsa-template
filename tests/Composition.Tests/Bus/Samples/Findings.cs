namespace Composition.Tests.Bus.Samples;

using Composition.Tests.Pipeline;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public interface IMarked : IMessage;

public sealed record MarkedCommand : ICommand<int>, IMarked, ISample;

public sealed class MarkedResponder(SampleLines lines) : ITestHandler<MarkedCommand, int> {
    public Task<Result<int>> HandleAsync(IEnvelope<MarkedCommand> envelope) {
        lines.Lines.Add("responder");
        return Task.FromResult<Result<int>>(7);
    }
}

public sealed class MarkedReaction(SampleLines lines) : ITestReaction<IMarked> {
    public Task<Result> HandleAsync(IEnvelope<IMarked> envelope) {
        lines.Lines.Add("marked");
        return Task.FromResult(Result.Success);
    }
}

public sealed record Locked(bool Reject) : ICommand<int>, ISample;

public sealed class LockedResponder(SampleLines lines) : ITestHandler<Locked, int> {
    public Task<Result<int>> HandleAsync(IEnvelope<Locked> envelope) {
        lines.Lines.Add("responder");
        return Task.FromResult<Result<int>>(1);
    }
}

public sealed class LockedSeen(SampleLines lines) : ITestReaction<Locked> {
    public Task<Result> HandleAsync(IEnvelope<Locked> envelope) {
        lines.Lines.Add("seen");
        return Task.FromResult(Result.Success);
    }
}

public sealed class LockedValidator(SampleLines lines) : Validator<Locked> {
    public override Error? Validate(IEnvelope<Locked> envelope) {
        lines.Lines.Add("validate");
        return envelope.Message.Reject ? new Error("locked.rejected", "The lock rejects it.") : null;
    }
}

public interface ISpill : IMessage;

public sealed record Spill : ISpill, ISample;

public sealed class SpillThrows : ITestReaction<Spill> {
    public Task<Result> HandleAsync(IEnvelope<Spill> envelope) => throw new InvalidOperationException("spill");
}

public sealed class SpillSeen(SampleLines lines) : ITestReaction<ISpill> {
    public Task<Result> HandleAsync(IEnvelope<ISpill> envelope) {
        lines.Lines.Add("seen");
        return Task.FromResult(Result.Success);
    }
}

public sealed class SpillCount(SampleLines lines) : AfterStep {
    public override Task AfterAsync(Envelope envelope) {
        lines.Lines.Add($"exceptions:{envelope.HandlerExceptions.Count}:{envelope.Exception is null}");
        return Task.CompletedTask;
    }
}

public sealed record Paused : ICommand<Unit>, ISample;

public sealed class PausedResponder(SampleLines lines) : ITestHandler<Paused, Unit> {
    public Task<Result<Unit>> HandleAsync(IEnvelope<Paused> envelope) {
        lines.Lines.Add("responder");
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }
}

public sealed class PausedSeen(SampleLines lines) : ITestReaction<Paused> {
    public Task<Result> HandleAsync(IEnvelope<Paused> envelope) {
        lines.Lines.Add("seen");
        return Task.FromResult(Result.Success);
    }
}

public sealed class PauseStep : BeforeStep {
    public override Task<object> BeforeAsync(Envelope envelope) {
        envelope.EndRun();
        return Task.FromResult(envelope.Message);
    }
}
