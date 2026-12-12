namespace Composition.Tests.Pipeline;

using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Commands;
using Umpire.Vsa.Events;
using Umpire.Vsa.Presenters;
using Umpire.Vsa.Requests;

public sealed class BehaviourDefaultsTests {
    static readonly IBehaviour[] StageBases = [
        new ProbeValidator(),
        new ProbeBeforeHook(),
        new ProbeAfterHook(),
        new ProbeBeforeStep(),
        new ProbeAfterStep(),
    ];

    static readonly IBehaviour[] HandlerBases = [
        new ProbeCommandHandler(),
        new ProbeRequestHandler(),
        new ProbeEventHandler(),
    ];

    static readonly IBehaviour[] HandlersWithOwnPriority = [
        new FirstCommandHandler(),
        new FirstRequestHandler(),
        new FirstEventHandler(),
        new FirstPresenter(),
    ];

    [TestCaseSource(nameof(StageBases))]
    public void A_validator_or_a_hook_base_sets_no_scope_and_the_priority_0(IBehaviour behaviour) {
        Assert.That(behaviour.Scope, Is.Null);
        Assert.That(behaviour.Priority, Is.Zero);
    }

    [TestCaseSource(nameof(HandlerBases))]
    public void A_handler_base_runs_each_publish_with_the_priority_0(IBehaviour behaviour) {
        Assert.That(behaviour.Scope, Is.EqualTo(TriggerScope.EachPublish));
        Assert.That(behaviour.Priority, Is.Zero);
    }

    [TestCaseSource(nameof(HandlersWithOwnPriority))]
    public void A_handler_of_each_base_gives_its_own_priority(IBehaviour behaviour) {
        Assert.That(behaviour.Priority, Is.EqualTo(5));
        Assert.That(behaviour.Scope, Is.EqualTo(TriggerScope.EachPublish));
    }

    [Test]
    public void A_presenter_runs_each_publish_with_the_priority_0() {
        IBehaviour presenter = new ProbePresenter();

        Assert.That(presenter.Scope, Is.EqualTo(TriggerScope.EachPublish));
        Assert.That(presenter.Priority, Is.Zero);
    }

    [Test]
    public void A_message_with_a_response_is_a_message() {
        Assert.That(typeof(IMessage).IsAssignableFrom(typeof(ProbeCommand)), Is.True);
    }

    [Test]
    public void A_result_with_no_value_is_a_success_or_an_error() {
        Result success = Result.Success;
        Result failure = new Error("probe.failed", "The probe failed.");

        Assert.That(success.IsSuccess, Is.True);
        Assert.That(failure.IsSuccess, Is.False);
        Assert.That(failure.Error?.Code, Is.EqualTo("probe.failed"));
        Assert.That(((IMessageResult)success).Value, Is.Null);
    }

    public sealed record ProbeCommand : ICommand<int>;

    public sealed record ProbeRequest : IRequest<ProbeResponse>;

    public sealed record ProbeResponse : IResponse;

    public sealed record FirstCommand : ICommand<int>;

    public sealed record FirstRequest : IRequest<ProbeResponse>;

    public sealed record Probed : IntegrationEvent;

    public sealed class ProbeValidator : Validator<ProbeCommand> {
        public override Error? Validate(IEnvelope<ProbeCommand> envelope) => null;
    }

    public sealed class ProbeBeforeHook : BeforeHook<ProbeCommand> {
        public override Task<ProbeCommand> BeforeAsync(IEnvelope<ProbeCommand> envelope) => Task.FromResult(envelope.Message);
    }

    public sealed class ProbeAfterHook : AfterHook<ProbeCommand> {
        public override Task AfterAsync(IEnvelope<ProbeCommand> envelope, IMessageResult outcome) => Task.CompletedTask;
    }

    public sealed class ProbeBeforeStep : BeforeStep {
        public override Task<object> BeforeAsync(Envelope envelope) => Task.FromResult(envelope.Message);
    }

    public sealed class ProbeAfterStep : AfterStep {
        public override Task AfterAsync(Envelope envelope) => Task.CompletedTask;
    }

    public sealed class ProbeCommandHandler : CommandHandler<ProbeCommand, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<ProbeCommand> envelope) => Task.FromResult<Result<int>>(0);
    }

    public sealed class ProbeRequestHandler : RequestHandler<ProbeRequest, ProbeResponse> {
        public override Task<Result<ProbeResponse>> HandleAsync(IEnvelope<ProbeRequest> envelope) =>
            Task.FromResult<Result<ProbeResponse>>(new ProbeResponse());
    }

    public sealed class ProbeEventHandler : IntegrationEventHandler<Probed> {
        public override Task<Result<Unit>> HandleAsync(IEnvelope<Probed> envelope) => Done;
    }

    public sealed class ProbePresenter() : Presenter(null!), IIntegrationEventHandler<Probed> {
        public Task<Result<Unit>> HandleAsync(IEnvelope<Probed> envelope) => Task.FromResult<Result<Unit>>(Unit.Value);
    }

    public sealed class FirstCommandHandler : CommandHandler<FirstCommand, int> {
        public override int Priority => 5;

        public override Task<Result<int>> HandleAsync(IEnvelope<FirstCommand> envelope) => Task.FromResult<Result<int>>(0);
    }

    public sealed class FirstRequestHandler : RequestHandler<FirstRequest, ProbeResponse> {
        public override int Priority => 5;

        public override Task<Result<ProbeResponse>> HandleAsync(IEnvelope<FirstRequest> envelope) =>
            Task.FromResult<Result<ProbeResponse>>(new ProbeResponse());
    }

    public sealed class FirstEventHandler : IntegrationEventHandler<Probed> {
        public override int Priority => 5;

        public override Task<Result<Unit>> HandleAsync(IEnvelope<Probed> envelope) => Done;
    }

    public sealed class FirstPresenter() : Presenter(null!), IIntegrationEventHandler<Probed> {
        public override int Priority => 5;

        public Task<Result<Unit>> HandleAsync(IEnvelope<Probed> envelope) => Task.FromResult<Result<Unit>>(Unit.Value);
    }
}
