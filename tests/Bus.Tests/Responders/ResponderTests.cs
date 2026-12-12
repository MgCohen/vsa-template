namespace Bus.Tests.Responders {
    using Bus.Tests.Responders.R1;
    using Bus.Tests.Responders.R2Nearest;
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

            Assert.That(error!.Message, Does.Contain("Bus.Tests.Responders.R2StartTie.TiedOrder")
                .And.Contain(nameof(LeftOrderResponder)).And.Contain(nameof(RightOrderResponder)));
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

namespace Bus.Tests.Responders.R1 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R1Module : Module;

    public record Answer : IMessage<int>;

    public interface ITextAnswer : IMessage<string>;

    public sealed record TwoAnswers : Answer, ITextAnswer;
}

namespace Bus.Tests.Responders.R2Nearest {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R2NearestModule : Module;

    public record Root : IMessage<string>;

    public record Middle : Root;

    public sealed record Leaf : Middle;

    public sealed class RootResponder : Responder<Root, string> {
        public override Task<Result<string>> HandleAsync(IEnvelope<Root> envelope) =>
            Task.FromResult<Result<string>>(nameof(RootResponder));
    }

    public sealed class MiddleResponder : Responder<Middle, string> {
        public override Task<Result<string>> HandleAsync(IEnvelope<Middle> envelope) =>
            Task.FromResult<Result<string>>(nameof(MiddleResponder));
    }
}

namespace Bus.Tests.Responders.R2StartTie {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R2StartTieModule : Module;

    public interface ILeftOrder : IMessage<int>;

    public interface IRightOrder : IMessage<int>;

    public sealed record TiedOrder : ILeftOrder, IRightOrder;

    public sealed class LeftOrderResponder : Responder<ILeftOrder, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<ILeftOrder> envelope) => Task.FromResult<Result<int>>(1);
    }

    public sealed class RightOrderResponder : Responder<IRightOrder, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<IRightOrder> envelope) => Task.FromResult<Result<int>>(2);
    }
}

namespace Bus.Tests.Responders.R2PublishTie {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R2PublishTieModule : Module;

    public interface ILeftCount : IMessage<int>;

    public interface IRightCount : IMessage<int>;

    public sealed class LeftCountResponder : Responder<ILeftCount, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<ILeftCount> envelope) => Task.FromResult<Result<int>>(1);
    }

    public sealed class RightCountResponder : Responder<IRightCount, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<IRightCount> envelope) => Task.FromResult<Result<int>>(2);
    }
}

namespace Bus.Tests.R2Unseen {
    using Bus.Tests.Responders.R2PublishTie;

    public sealed record UnseenTie : ILeftCount, IRightCount;
}

namespace Bus.Tests.Responders.R3 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R3Module : Module;

    public sealed record Rang : IMessage;

    public sealed class FirstRangReaction(Lines lines) : Reaction<Rang> {
        public override Task<Result> HandleAsync(IEnvelope<Rang> envelope) {
            lines.Add(nameof(FirstRangReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class SecondRangReaction(Lines lines) : Reaction<Rang> {
        public override Task<Result> HandleAsync(IEnvelope<Rang> envelope) {
            lines.Add(nameof(SecondRangReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class ThirdRangReaction(Lines lines) : Reaction<Rang> {
        public override Task<Result> HandleAsync(IEnvelope<Rang> envelope) {
            lines.Add(nameof(ThirdRangReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.Responders.R4 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R4Module : Module;

    public sealed record Asked : IMessage<int>;

    public sealed class AskedReaction(Lines lines) : Reaction<Asked> {
        public override Task<Result> HandleAsync(IEnvelope<Asked> envelope) {
            lines.Add(nameof(AskedReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.Responders.R5 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R5Module : Module;

    public sealed record Ignored : IMessage;

    public sealed record IgnoredQuestion : IMessage<int>;
}
