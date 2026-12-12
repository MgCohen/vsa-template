namespace Bus.Tests.Responders {
    using Bus.Tests.Responders.R1;
    using Bus.Tests.Responders.R2Nearest;
    using Bus.Tests.Responders.R2Distance;
    using Bus.Tests.R2Unseen;
    using Bus.Tests.Responders.R2PublishTie;
    using Bus.Tests.Responders.R2StartTie;
    using Bus.Tests.Responders.R3;
    using Bus.Tests.Responders.R4;
    using Bus.Tests.Responders.R5;
    using Umpire.Messages.Contracts;

    public sealed class ResponderTests {
        static readonly TestCaseData[] Unhandled = [
            new TestCaseData(new Ignored()).SetArgDisplayNames("IMessage"),
            new TestCaseData(new IgnoredQuestion()).SetArgDisplayNames("IMessage<R>"),
        ];

        [Test]
        public void R1_a_message_with_two_response_types_stops_the_start() {
            var error = Assert.Throws<InvalidOperationException>(() => TestBus.Start(new R1Module()));

            Assert.That(error!.Message, Does.StartWith(
                "Bus.Tests.Responders.R1.TwoAnswers is a message with 2 responses"));
        }

        [Test]
        public async Task R2_the_nearest_responder_gives_the_response() {
            await using var bus = TestBus.Start(new R2NearestModule());

            var leaf = await bus.Publish(new Leaf());
            var root = await bus.Publish(new Root());

            Assert.That(leaf.Value, Is.EqualTo("MiddleResponder"));
            Assert.That(root.Value, Is.EqualTo("RootResponder"));
        }

        [Test]
        public void R2_two_responders_at_the_same_distance_stop_the_start() {
            var error = Assert.Throws<InvalidOperationException>(() => TestBus.Start(new R2StartTieModule()));

            Assert.That(error!.Message, Does.StartWith("Bus.Tests.Responders.R2StartTie.TiedOrder has two nearest responders:")
                .And.Contain(nameof(LeftOrderResponder)).And.Contain(nameof(RightOrderResponder)));
        }

        [Test]
        public void R2_G3_nearest_means_no_narrower_handled_type_so_a_base_class_and_an_unrelated_interface_tie_and_stop_the_start() {
            var error = Assert.Throws<InvalidOperationException>(() => TestBus.Start(new R2DistanceModule()));

            Assert.That(error!.Message, Does.StartWith("Bus.Tests.Responders.R2Distance.Third has two nearest responders:")
                .And.Contain(nameof(FirstResponder)).And.Contain(nameof(MarkedResponder)));
        }

        [Test]
        public async Task R2_a_publish_of_a_type_that_the_start_did_not_see_throws_for_two_nearest_responders() {
            await using var bus = TestBus.Start(new R2PublishTieModule());

            var error = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Publish(new UnseenTie()));

            Assert.That(error!.Message, Does.StartWith("Bus.Tests.R2Unseen.UnseenTie has two nearest responders:"));
        }

        [Test]
        public async Task R3_each_reaction_of_a_message_runs() {
            await using var bus = TestBus.Start(new R3Module());

            var result = await bus.Publish(new Rang());

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(bus.Lines, Is.EquivalentTo(new[] { "FirstRangReaction", "SecondRangReaction", "ThirdRangReaction" }));
        }

        [Test]
        public async Task R4_a_message_with_a_response_and_only_reactions_does_not_run_and_gives_the_no_handler_error() {
            await using var bus = TestBus.Start(new R4Module());

            var result = await bus.Publish(new Asked());

            Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
            Assert.That(bus.Lines, Is.Empty);
        }

        [TestCaseSource(nameof(Unhandled))]
        public async Task R5_a_message_with_no_handler_gives_the_no_handler_error(IMessage message) {
            await using var bus = TestBus.Start(new R5Module());

            var result = await bus.Publish(message);

            Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
        }
    }
}
