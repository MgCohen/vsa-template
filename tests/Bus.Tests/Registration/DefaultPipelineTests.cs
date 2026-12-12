namespace Bus.Tests.Registration {
    using Bus.Tests.Registration.G5Hooks;
    using Bus.Tests.Registration.G5Own;
    using Bus.Tests.Registration.G5Without;
    using Bus.Tests.Registration.G6Handler;
    using Bus.Tests.Registration.G6Hook;
    using Bus.Tests.G5Unseen;
    using Microsoft.Extensions.DependencyInjection;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class DefaultPipelineTests {
        [Test]
        public async Task G5_the_default_pipeline_runs_the_validators_and_hooks_of_its_messages() {
            await using var bus = TestBus.Start(new G5HooksModule());

            var result = await bus.Publish(new Hooked());

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(bus.Lines, Is.EqualTo(new[] { "HookedCheck", "HookedBeforeHook", "HookedReaction", "HookedAfterHook" }));
        }

        [Test]
        public async Task G5_F1_a_default_pipeline_of_the_consumer_replaces_the_default_and_runs_only_when_no_other_pipeline_is_reached() {
            await using var bus = TestBus.Start(
                [new G5OwnModule()],
                services => services.AddDefaultPipeline(new PipelineBuilder<IMessage>().Runner<OwnDefaultRunner>()),
                new PipelineBuilder<Owned>().Filter<IHandler>(type => type == typeof(OwnedReaction)));

            await bus.Publish(new Owned());
            await bus.Publish(new Lone());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "OwnedReaction", "OwnDefaultRunner", "LoneReaction" }));
        }

        [Test]
        public void G5_a_default_pipeline_of_a_type_that_is_not_IMessage_fails() {
            var error = Assert.Throws<ArgumentException>(
                () => new ServiceCollection().AddDefaultPipeline(new PipelineBuilder<Owned>()));

            Assert.That(error!.Message, Does.StartWith(
                "The default pipeline takes each message, so its type is IMessage, not Bus.Tests.Registration.G5Own.Owned. "
                + "Use new PipelineBuilder<IMessage>()."));
        }

        [Test]
        public async Task G5_without_the_default_pipeline_a_handler_of_another_pipeline_runs() {
            await using var bus = TestBus.Start(
                [new G5WithoutModule()], services => services.WithoutDefaultPipeline(), new PipelineBuilder<Piped>());

            var result = await bus.Publish(new Piped());

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(bus.Lines, Is.EqualTo(new[] { "PipedReaction" }));
        }

        [Test]
        public async Task G5_without_the_default_pipeline_a_publish_of_a_type_that_the_start_did_not_see_names_the_missing_pipeline() {
            await using var bus = TestBus.Start(
                [new G5WithoutModule()], services => services.WithoutDefaultPipeline(), new PipelineBuilder<Piped>());

            var result = await bus.Publish(new Unpiped());

            Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
            Assert.That(result.Error?.Message, Is.EqualTo(
                "Bus.Tests.G5Unseen.Unpiped has the handlers UnpipedReaction, but no pipeline takes them, "
                + "and the bus has no default pipeline. Add new PipelineBuilder<Unpiped>(), or remove services.WithoutDefaultPipeline()."));
            Assert.That(bus.Lines, Is.Empty);
        }

        [Test]
        public void G6_a_handler_that_no_pipeline_takes_with_no_default_pipeline_stops_the_start_and_names_each_fix() {
            var error = Assert.Throws<InvalidOperationException>(() => TestBus.Start(
                [new G6HandlerModule()], services => services.WithoutDefaultPipeline()));

            Assert.That(error!.Message, Is.EqualTo(
                "Bus.Tests.Registration.G6Handler.StrayReaction is a handler of Stray, and no pipeline takes it, "
                + "and the bus has no default pipeline, so it never runs." + Environment.NewLine
                + "Do one of these:" + Environment.NewLine
                + "- To give Stray its own pipeline: add new PipelineBuilder<Stray>()." + Environment.NewLine
                + "- To keep the default pipeline: remove services.WithoutDefaultPipeline()."));
        }

        [Test]
        public void G6_a_hook_that_no_pipeline_accepts_with_no_default_pipeline_stops_the_start_and_names_each_fix() {
            var error = Assert.Throws<InvalidOperationException>(() => TestBus.Start(
                [new G6HookModule()],
                services => services.WithoutDefaultPipeline(),
                new PipelineBuilder<Watched>().Filter<IAfterCall>(_ => false)));

            Assert.That(error!.Message, Is.EqualTo(
                "Bus.Tests.Registration.G6Hook.WatchedAfterHook is an after hook of Watched, and no pipeline accepts it, "
                + "and the bus has no default pipeline, so it never runs." + Environment.NewLine
                + "Do one of these:" + Environment.NewLine
                + "- To give Watched its own pipeline: add new PipelineBuilder<Watched>(), and handle the message with a handler."
                + Environment.NewLine
                + "- To run it in a pipeline that refuses it: make the Where or Filter of that pipeline accept WatchedAfterHook."
                + Environment.NewLine
                + "- To run it in a pipeline of a wider type: make it an after hook of that wider type." + Environment.NewLine
                + "- To keep the default pipeline: remove services.WithoutDefaultPipeline()."));
        }
    }

    public sealed class OwnDefaultRunner(Lines lines) : IRunner {
        public Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
            lines.Add(nameof(OwnDefaultRunner));
            return run(envelope);
        }
    }
}
