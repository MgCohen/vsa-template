namespace Composition.Tests.Bus.Settings;

using Composition.Tests.Bus.Scoped;
using Composition.Tests.Pipeline;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public interface IFareSeen;

public sealed record Fare : ICommand<int>;

public sealed class FareSeen(ScopeLines lines) : LoggedReaction<Fare>(lines, "fare:seen"), IFareSeen;

public sealed class FareResponder(ScopeLines lines) : ITestHandler<Fare, int> {
    public Task<Result<int>> HandleAsync(IEnvelope<Fare> envelope) {
        lines.Lines.Add("fare:respond");
        return Task.FromResult<Result<int>>(9);
    }
}

public interface IRideSeen;

public sealed record Ride : ICommand<int>;

public sealed class RideSeen(ScopeLines lines) : LoggedReaction<Ride>(lines, "ride:seen"), IRideSeen;

public sealed class RideResponder(ScopeLines lines) : ITestHandler<Ride, int> {
    public Task<Result<int>> HandleAsync(IEnvelope<Ride> envelope) {
        lines.Lines.Add("ride:respond");
        return Task.FromResult<Result<int>>(1);
    }
}

public sealed class RideCheck(ScopeLines lines) : Validator<Ride> {
    public override Error? Validate(IEnvelope<Ride> envelope) {
        lines.Lines.Add("check");
        return null;
    }
}

public sealed class RidePipe(ScopeLines lines) : BeforeHook<Ride> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task<Ride> BeforeAsync(IEnvelope<Ride> envelope) {
        lines.Lines.Add("pipe");
        return Task.FromResult(envelope.Message);
    }
}

public sealed class RideEach(ScopeLines lines) : BeforeHook<Ride> {
    public override TriggerScope? Scope => TriggerScope.EachHandler;

    public override Task<Ride> BeforeAsync(IEnvelope<Ride> envelope) {
        lines.Lines.Add("each");
        return Task.FromResult(envelope.Message);
    }
}
