namespace Bus.Tests.Registration {
    using Bus.Tests.Registration.Lonely;
    using Microsoft.Extensions.DependencyInjection;
    using Umpire.Config;
    using Umpire.Messages.Handlers;

    public sealed class StartTests {
        [TestCase("off", MessageCheckLevel.Off)]
        [TestCase("Info", MessageCheckLevel.Info)]
        [TestCase("WARNING", MessageCheckLevel.Warning)]
        [TestCase("error", MessageCheckLevel.Error)]
        public void A_check_level_comes_from_the_config(string text, MessageCheckLevel level) {
            var checks = MessageChecks.From(UmpireConfig.Parse($"[umpire.messages]\nno_handler = \"{text}\"\n"));

            Assert.That(checks.NoHandler, Is.EqualTo(level));
            Assert.That(checks.OnlyDefault, Is.EqualTo(MessageCheckLevel.Info));
        }

        [Test]
        public void A_check_level_that_is_not_known_fails() {
            var error = Assert.Throws<InvalidOperationException>(
                () => MessageChecks.From(UmpireConfig.Parse("[umpire.messages]\nonly_default = \"loud\"\n")));

            Assert.That(error!.Message, Is.EqualTo(
                "The table [umpire.messages] of the TOML text does not fit MessageChecks: "
                + "The value 'only_default' of MessageChecks is not valid."));
        }

        [Test]
        public void A_message_with_no_handler_stops_the_start_when_its_check_level_is_error() {
            var error = Assert.Throws<InvalidOperationException>(() => TestBus.Start(
                [new LonelyModule()], services => services.AddSingleton(new MessageChecks { NoHandler = MessageCheckLevel.Error })));

            Assert.That(error!.Message, Does.StartWith("Bus.Tests.Registration.Lonely.LonelyQuestion has no handler"));
        }

        [Test]
        public void A_filter_of_a_type_that_is_not_a_kind_fails() {
            var error = Assert.Throws<ArgumentException>(() => new PipelineBuilder<LonelyQuestion>().Where<string>(typeof(object)));

            Assert.That(error!.Message, Does.StartWith("System.String is not a kind of a pipeline filter."));
        }

        [Test]
        public void G2_a_filter_type_that_is_not_of_the_filter_kind_fails() {
            var error = Assert.Throws<ArgumentException>(
                () => new PipelineBuilder<LonelyQuestion>().Where<IValidation>(typeof(string)));

            Assert.That(error!.Message, Is.EqualTo(
                "System.String is not a filter type of the kind IValidation. "
                + "Use a type that implements IValidation, a marker interface, a base class, "
                + "or an open generic base of IValidation with the message as its first type parameter, "
                + "and no other type parameter. (Parameter 'type')"));
        }

        [Test]
        public void A_pipeline_of_a_type_that_is_not_a_message_fails() {
            var error = Assert.Throws<ArgumentException>(
                () => new ServiceCollection().AddPipeline(new PipelineBuilder<string>()));

            Assert.That(error!.Message, Does.StartWith("System.String is not a message, so it has no pipeline on the bus."));
        }
    }
}

namespace Bus.Tests.Registration.Lonely {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class LonelyModule : Module;

    public sealed record LonelyQuestion : IMessage<int>;
}
