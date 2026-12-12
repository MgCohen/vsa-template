namespace Bus.Tests.Registration {
    using Bus.Tests.OrphanUnseen;
    using Bus.Tests.Registration.G6Derived;
    using Bus.Tests.Registration.G6Dual;
    using Bus.Tests.Registration.G6Empty;
    using Bus.Tests.Registration.G6Validator;
    using Microsoft.Extensions.DependencyInjection;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class OrphanTests {
        [Test]
        public void G6_a_validator_that_no_pipeline_accepts_with_no_default_pipeline_stops_the_start_and_names_each_fix() {
            var error = Assert.Throws<InvalidOperationException>(() => TestBus.Start(
                [new G6ValidatorModule()],
                services => services.WithoutDefaultPipeline(),
                new PipelineBuilder<Coined>().Filter<IValidation>(_ => false)));

            Assert.That(error!.Message, Is.EqualTo(
                "Bus.Tests.Registration.G6Validator.CoinedCheck is a validator of Coined, and no pipeline accepts it, "
                + "and the bus has no default pipeline, so it never runs." + Environment.NewLine
                + "Do one of these:" + Environment.NewLine
                + "- To give Coined its own pipeline: add new PipelineBuilder<Coined>(), and handle the message with a handler."
                + Environment.NewLine
                + "- To run it in a pipeline that refuses it: make the Where or Filter of that pipeline accept CoinedCheck."
                + Environment.NewLine
                + "- To run it in a pipeline of a wider type: make it a validator of that wider type." + Environment.NewLine
                + "- To keep the default pipeline: remove services.WithoutDefaultPipeline()."));
        }

        [Test]
        public async Task G6_a_validator_of_a_derived_validator_base_that_a_pipeline_names_is_no_orphan() {
            await using var bus = TestBus.Start(
                [new G6DerivedModule()],
                services => services.WithoutDefaultPipeline(),
                new PipelineBuilder<IPassing>().Where<IValidation>(typeof(GateValidator<>)));

            var result = await bus.Publish(new Passed());

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(bus.Lines, Is.EqualTo(new[] { "PassedCheck", "PassedReaction" }));
        }

        [Test]
        public async Task G2_G6_a_hook_that_a_pipeline_refuses_as_a_before_hook_and_accepts_as_an_after_hook_runs_only_after() {
            await using var bus = TestBus.Start(
                [new G6DualModule()],
                services => services.WithoutDefaultPipeline(),
                new PipelineBuilder<IDual>().Where<IBeforeCall, IDualMark>());

            await bus.Publish(new Dual());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "DualReaction", "DualHook after" }));
        }

        [Test]
        public async Task R4_with_no_default_pipeline_a_command_with_only_reactions_gives_the_no_responder_text() {
            await using var bus = TestBus.Start([new G6EmptyModule()], services => services.WithoutDefaultPipeline());

            var result = await bus.Publish(new Taxed());

            Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
            Assert.That(result.Error?.Message, Is.EqualTo(
                "Bus.Tests.OrphanUnseen.Taxed returns Int32, and it has no responder, so its reactions do not run. "
                + "Add a responder: a class that implements IHandler<Taxed, Int32>, directly or through a handler base."));
            Assert.That(bus.Lines, Is.Empty);
        }

        [Test]
        public async Task G6_with_no_default_pipeline_the_no_pipeline_text_names_only_the_responder_that_no_pipeline_takes() {
            await using var bus = TestBus.Start(
                [new G6EmptyModule()],
                services => services.WithoutDefaultPipeline(),
                new PipelineBuilder<Loaned>().Where<IHandler, LoanedReaction>());

            var result = await bus.Publish(new Loaned());

            Assert.That(result.Error?.Message, Is.EqualTo(
                "Bus.Tests.OrphanUnseen.Loaned has the handlers LoanedResponder, but no pipeline takes them, "
                + "and the bus has no default pipeline. Add new PipelineBuilder<Loaned>(), or remove services.WithoutDefaultPipeline()."));
            Assert.That(bus.Lines, Is.Empty);
        }
    }
}
