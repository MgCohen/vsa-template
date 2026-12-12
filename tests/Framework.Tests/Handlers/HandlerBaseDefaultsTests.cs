namespace Framework.Tests.Handlers.BaseDefaults {
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;
    using Umpire.Vsa.Commands;
    using Umpire.Vsa.Events;
    using Umpire.Vsa.Presenters;
    using Umpire.Vsa.Requests;

    public sealed class HandlerBaseDefaultsTests {
        static readonly TestCaseData[] HandlerBases = [
            new TestCaseData(new DefaultCommandHandler()).SetArgDisplayNames("CommandHandler"),
            new TestCaseData(new DefaultRequestHandler()).SetArgDisplayNames("RequestHandler"),
            new TestCaseData(new DefaultEventHandler()).SetArgDisplayNames("IntegrationEventHandler"),
            new TestCaseData(new DefaultPresenter()).SetArgDisplayNames("Presenter"),
        ];

        static readonly TestCaseData[] HandlersWithOwnPriority = [
            new TestCaseData(new FirstCommandHandler()).SetArgDisplayNames("CommandHandler"),
            new TestCaseData(new FirstRequestHandler()).SetArgDisplayNames("RequestHandler"),
            new TestCaseData(new FirstEventHandler()).SetArgDisplayNames("IntegrationEventHandler"),
            new TestCaseData(new FirstPresenter()).SetArgDisplayNames("Presenter"),
        ];

        [TestCaseSource(nameof(HandlerBases))]
        public void T3_T9_a_vsa_handler_base_runs_each_publish_with_the_priority_0(IBehaviour behaviour) {
            Assert.That(behaviour.Scope, Is.EqualTo(TriggerScope.EachPublish));
            Assert.That(behaviour.Priority, Is.Zero);
        }

        [TestCaseSource(nameof(HandlersWithOwnPriority))]
        public void T9_a_handler_of_each_vsa_base_gives_its_own_priority_and_keeps_each_publish(IBehaviour behaviour) {
            Assert.That(behaviour.Priority, Is.EqualTo(5));
            Assert.That(behaviour.Scope, Is.EqualTo(TriggerScope.EachPublish));
        }

        [Test]
        public void M3_an_integration_event_is_a_message_with_no_response() {
            Assert.That(typeof(IMessage).IsAssignableFrom(typeof(Defaulted)), Is.True);
            Assert.That(
                typeof(Defaulted).GetInterfaces().Where(type => type.IsGenericType)
                    .Select(type => type.GetGenericTypeDefinition()),
                Does.Not.Contain(typeof(IMessage<>)));
        }
    }

    public sealed record DefaultCommand : ICommand<int>;

    public sealed record FirstCommand : ICommand<int>;

    public sealed record DefaultRequest : IRequest<DefaultResponse>;

    public sealed record FirstRequest : IRequest<DefaultResponse>;

    public sealed record DefaultResponse : IResponse;

    public sealed record Defaulted : IntegrationEvent;

    public sealed class DefaultCommandHandler : CommandHandler<DefaultCommand, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<DefaultCommand> envelope) => Task.FromResult<Result<int>>(0);
    }

    public sealed class DefaultRequestHandler : RequestHandler<DefaultRequest, DefaultResponse> {
        public override Task<Result<DefaultResponse>> HandleAsync(IEnvelope<DefaultRequest> envelope) =>
            Task.FromResult<Result<DefaultResponse>>(new DefaultResponse());
    }

    public sealed class DefaultEventHandler : IntegrationEventHandler<Defaulted> {
        public override Task<Result> HandleAsync(IEnvelope<Defaulted> envelope) => Done;
    }

    public sealed class DefaultPresenter() : Presenter(null!), IIntegrationEventHandler<Defaulted> {
        public Task<Result> HandleAsync(IEnvelope<Defaulted> envelope) => Task.FromResult(Result.Success);
    }

    public sealed class FirstCommandHandler : CommandHandler<FirstCommand, int> {
        public override int Priority => 5;

        public override Task<Result<int>> HandleAsync(IEnvelope<FirstCommand> envelope) => Task.FromResult<Result<int>>(0);
    }

    public sealed class FirstRequestHandler : RequestHandler<FirstRequest, DefaultResponse> {
        public override int Priority => 5;

        public override Task<Result<DefaultResponse>> HandleAsync(IEnvelope<FirstRequest> envelope) =>
            Task.FromResult<Result<DefaultResponse>>(new DefaultResponse());
    }

    public sealed class FirstEventHandler : IntegrationEventHandler<Defaulted> {
        public override int Priority => 5;

        public override Task<Result> HandleAsync(IEnvelope<Defaulted> envelope) => Done;
    }

    public sealed class FirstPresenter() : Presenter(null!), IIntegrationEventHandler<Defaulted> {
        public override int Priority => 5;

        public Task<Result> HandleAsync(IEnvelope<Defaulted> envelope) => Task.FromResult(Result.Success);
    }
}
