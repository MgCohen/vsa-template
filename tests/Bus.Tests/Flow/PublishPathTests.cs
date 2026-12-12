namespace Bus.Tests.Flow {
    using Bus.Tests.Flow.Paths.CommandRoute;
    using Bus.Tests.Flow.Paths.Idle;
    using Bus.Tests.Flow.Paths.LocalFaults;
    using Bus.Tests.Flow.Paths.NoValue;
    using Bus.Tests.Flow.Paths.ObjectPublish;
    using Bus.Tests.Flow.Paths.Quiet;
    using Bus.Tests.Flow.Paths.Tapped;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;
    using MessageBus = Umpire.Messages.Handlers.Bus;

    public sealed class PublishPathTests {
        [Test]
        public async Task M1_a_publish_by_object_gives_the_reject_error_of_a_validator() {
            await using var bus = TestBus.Start(new ObjectPublishModule());

            var result = await ((MessageBus)bus.Bus).PublishObject(new Hit());

            Assert.That(result.Error, Is.EqualTo(new Error("hit.rejected", "The hit is rejected.")));
            Assert.That(bus.Lines, Is.EqualTo(new[] { "HitCheck" }));
        }

        [Test]
        public async Task R5_a_publish_by_object_of_a_message_with_a_unit_response_and_no_handler_gives_the_no_handler_error() {
            await using var bus = TestBus.Start(new IdleModule());

            var result = await ((MessageBus)bus.Bus).PublishObject(new Idled());

            Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
        }

        [Test]
        public async Task M1_a_publish_by_object_of_an_event_runs_its_reactions() {
            await using var bus = TestBus.Start(new ObjectPublishModule());

            var result = await ((MessageBus)bus.Bus).PublishObject(new Scored());

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(bus.Lines, Is.EqualTo(new[] { "ScoredReaction" }));
        }

        [Test]
        public async Task M2_a_run_that_ends_before_the_responder_with_no_error_gives_the_no_value_error() {
            await using var bus = TestBus.Start(new NoValueModule(), new PipelineBuilder<Forged>().Runner<SkipRunner>());

            var result = await bus.Publish(new Forged());

            Assert.That(result.Error?.Code, Is.EqualTo("message.no_value"));
            Assert.That(result.Error?.Message, Is.EqualTo(
                "Bus.Tests.Flow.Paths.NoValue.Forged returns Int32, and its run ended before the responder, "
                + "so the publish has no value. To stop a message with a value, use Reject(error)."));
            Assert.That(bus.Lines, Is.EqualTo(new[] { "SkipRunner" }));
        }

        [Test]
        public async Task F2_a_later_pipeline_sees_only_its_own_handler_exceptions_and_the_caller_gets_all() {
            await using var bus = TestBus.Start(
                new LocalFaultsModule(), new PipelineBuilder<ISpilled>(), new PipelineBuilder<Spilled>());

            var result = await bus.Publish(new Spilled());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "seen:first", "seen:second" }));
            Assert.That(result.Envelope!.HandlerExceptions.Select(e => e.Message), Is.EqualTo(new[] { "first", "second" }));
        }

        [Test]
        public async Task G3_a_wide_command_pipeline_runs_a_command_of_no_nearer_pipeline_and_not_a_command_of_a_nearer_one() {
            await using var bus = TestBus.Start(
                new CommandRouteModule(),
                new PipelineBuilder(typeof(ICommand<>)).Runner<CommandRunner>(),
                new PipelineBuilder<Feinted>().Runner<FeintRunner>());

            var changed = await bus.Publish(new Changed());
            var feinted = await bus.Publish(new Feinted());

            Assert.That(changed.Value, Is.EqualTo(2));
            Assert.That(feinted.Value, Is.EqualTo(1));
            Assert.That(bus.Lines, Is.EqualTo(new[] { "command:Changed", "feint:Feinted" }));
        }

        [Test]
        public async Task F1_a_reached_pipeline_with_no_handler_for_the_message_runs_no_runner_no_validator_and_no_hook() {
            await using var bus = TestBus.Start(
                new QuietModule(),
                new PipelineBuilder<IQuiet>().Runner<WideQuietRunner>(),
                new PipelineBuilder<Hushed>().Runner<NearQuietRunner>()
                    .Filter<IValidation>(_ => false).Filter<IAfterCall>(_ => false));

            await bus.Publish(new Hushed());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "NearQuietRunner", "HushedReaction" }));
        }

        [Test]
        public async Task R3_a_failed_reaction_next_to_the_responder_does_not_change_the_response_or_its_result_type() {
            await using var bus = TestBus.Start(new TappedModule());

            Result<int> result = await bus.Publish(new Tapped());

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value, Is.EqualTo(3));
            Assert.That(bus.Lines, Is.EqualTo(new[] { "FailedTappedReaction", "TappedResponder", "outcome:Result`1" }));
        }
    }
}
