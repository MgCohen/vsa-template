namespace Bus.Tests.Model {
    using Bus.Tests.Model.M2;
    using Bus.Tests.Model.M3;
    using Bus.Tests.Model.M4;
    using Bus.Tests.Model.M5;
    using Bus.Tests.Model.M6;
    using Bus.Tests.Model.M7;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class ModelTests {
        static readonly TestCaseData[] KindBases = [
            new TestCaseData(new KindValidator(), typeof(IValidation)).SetArgDisplayNames("Validator"),
            new TestCaseData(new KindBeforeHook(), typeof(IBeforeCall)).SetArgDisplayNames("BeforeHook"),
            new TestCaseData(new KindAfterHook(), typeof(IAfterCall)).SetArgDisplayNames("AfterHook"),
        ];

        [Test]
        public async Task M2_a_publish_of_a_message_with_a_response_returns_the_value_of_its_responder() {
            await using var bus = TestBus.Start(new M2Module());

            Result<int> result = await bus.Publish(new Doubled(4));

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value, Is.EqualTo(8));
        }

        [Test]
        public async Task M2_a_publish_of_a_message_with_no_response_returns_a_result_with_no_value() {
            await using var bus = TestBus.Start(new M2Module());

            Result result = await bus.Publish(new Noted("one"));

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(((IMessageResult)result).Value, Is.Null);
            Assert.That(bus.Lines, Is.EqualTo(new[] { "NotedReaction one" }));
        }

        [Test]
        public async Task M3_a_command_has_a_response_and_an_event_is_a_message_with_no_response() {
            await using var bus = TestBus.Start(new M3Module());

            Result<int> added = await bus.Publish(new Added(2));
            Result rang = await bus.Publish(new Rang());

            Assert.That(typeof(IMessage<int>).IsAssignableFrom(typeof(Added)), Is.True);
            Assert.That(typeof(IMessage).IsAssignableFrom(typeof(Rang)), Is.True);
            Assert.That(typeof(Rang).GetInterfaces().Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IMessage<>)), Is.Empty);
            Assert.That(added.Value, Is.EqualTo(3));
            Assert.That(rang.IsSuccess, Is.True);
        }

        [TestCase(typeof(IHandler))]
        [TestCase(typeof(IValidation))]
        [TestCase(typeof(IBeforeCall))]
        [TestCase(typeof(IAfterCall))]
        public void M4_each_kind_of_behaviour_is_a_behaviour(Type kind) {
            Assert.That(typeof(IBehaviour).IsAssignableFrom(kind), Is.True);
        }

        [TestCaseSource(nameof(KindBases))]
        public void M4_T9_the_base_class_of_a_kind_gives_no_scope_and_the_priority_0(IBehaviour behaviour, Type kind) {
            Assert.That(kind.IsInstanceOfType(behaviour), Is.True);
            Assert.That(behaviour.Scope, Is.Null);
            Assert.That(behaviour.Priority, Is.Zero);
        }

        [Test]
        public async Task M5_a_handler_with_a_response_is_the_responder_and_a_handler_with_no_response_is_a_reaction() {
            await using var bus = TestBus.Start(new M5Module());

            var result = await bus.Publish(new Counted(5));

            Assert.That(result.Value, Is.EqualTo(6));
            Assert.That(bus.Lines, Is.EquivalentTo(new[] { "CountedResponder 5", "CountedReaction 5" }));
        }

        [Test]
        public async Task M6_a_hook_runs_in_each_reached_pipeline_that_its_message_type_matches() {
            await using var bus = TestBus.Start(
                new M6Module(), new PipelineBuilder<IFirstSide>(), new PipelineBuilder<ISecondSide>());

            await bus.Publish(new BothSides());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "SidesHook", "FirstSideReaction", "SidesHook", "SecondSideReaction" }));
        }

        [Test]
        public async Task M7_a_hook_of_a_wide_type_runs_one_time_for_each_publish_of_each_message_of_that_type() {
            await using var bus = TestBus.Start(new M7Module(), new PipelineBuilder<IAudited>());

            await bus.Publish(new Paid());
            await bus.Publish(new Shipped());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "PaidReaction", "AuditHook Paid", "ShippedReaction", "AuditHook Shipped" }));
        }
    }
}

namespace Bus.Tests.Model.M2 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class M2Module : Module;

    public sealed record Doubled(int Value) : IMessage<int>;

    public sealed record Noted(string Text) : IMessage;

    public sealed class DoubledResponder : Responder<Doubled, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<Doubled> envelope) =>
            Task.FromResult<Result<int>>(envelope.Message.Value * 2);
    }

    public sealed class NotedReaction(Lines lines) : Reaction<Noted> {
        public override Task<Result> HandleAsync(IEnvelope<Noted> envelope) {
            lines.Add($"{nameof(NotedReaction)} {envelope.Message.Text}");
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.Model.M3 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class M3Module : Module;

    public sealed record Added(int Value) : ICommand<int>;

    public sealed record Rang : IEvent;

    public sealed class AddedResponder : Responder<Added, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<Added> envelope) =>
            Task.FromResult<Result<int>>(envelope.Message.Value + 1);
    }

    public sealed class RangReaction : Reaction<Rang> {
        public override Task<Result> HandleAsync(IEnvelope<Rang> envelope) => Task.FromResult(Result.Success);
    }
}

namespace Bus.Tests.Model.M4 {
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed record Kind : IMessage;

    public sealed class KindValidator : Validator<Kind> {
        public override Error? Validate(IEnvelope<Kind> envelope) => null;
    }

    public sealed class KindBeforeHook : BeforeHook<Kind> {
        public override Task<Kind> BeforeAsync(IEnvelope<Kind> envelope) => Task.FromResult(envelope.Message);
    }

    public sealed class KindAfterHook : AfterHook<Kind> {
        public override Task AfterAsync(IEnvelope<Kind> envelope, IMessageResult outcome) => Task.CompletedTask;
    }
}

namespace Bus.Tests.Model.M5 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class M5Module : Module;

    public sealed record Counted(int Value) : IMessage<int>;

    public sealed class CountedResponder(Lines lines) : Responder<Counted, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<Counted> envelope) {
            lines.Add($"{nameof(CountedResponder)} {envelope.Message.Value}");
            return Task.FromResult<Result<int>>(envelope.Message.Value + 1);
        }
    }

    public sealed class CountedReaction(Lines lines) : Reaction<Counted> {
        public override Task<Result> HandleAsync(IEnvelope<Counted> envelope) {
            lines.Add($"{nameof(CountedReaction)} {envelope.Message.Value}");
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.Model.M6 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class M6Module : Module;

    public interface IFirstSide : IMessage;

    public interface ISecondSide : IMessage;

    public sealed record BothSides : IFirstSide, ISecondSide;

    public sealed class FirstSideReaction(Lines lines) : Reaction<IFirstSide> {
        public override Task<Result> HandleAsync(IEnvelope<IFirstSide> envelope) {
            lines.Add(nameof(FirstSideReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class SecondSideReaction(Lines lines) : Reaction<ISecondSide> {
        public override Task<Result> HandleAsync(IEnvelope<ISecondSide> envelope) {
            lines.Add(nameof(SecondSideReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class SidesHook(Lines lines) : BeforeHook<BothSides> {
        public override TriggerScope? Scope => TriggerScope.EachPipeline;

        public override Task<BothSides> BeforeAsync(IEnvelope<BothSides> envelope) {
            lines.Add(nameof(SidesHook));
            return Task.FromResult(envelope.Message);
        }
    }
}

namespace Bus.Tests.Model.M7 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class M7Module : Module;

    public interface IAudited : IMessage;

    public sealed record Paid : IAudited;

    public sealed record Shipped : IAudited;

    public sealed class PaidReaction(Lines lines) : Reaction<Paid> {
        public override Task<Result> HandleAsync(IEnvelope<Paid> envelope) {
            lines.Add(nameof(PaidReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class ShippedReaction(Lines lines) : Reaction<Shipped> {
        public override Task<Result> HandleAsync(IEnvelope<Shipped> envelope) {
            lines.Add(nameof(ShippedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class AuditHook(Lines lines) : AfterHook<IAudited> {
        public override TriggerScope? Scope => TriggerScope.EachPublish;

        public override Task AfterAsync(IEnvelope<IAudited> envelope, IMessageResult outcome) {
            lines.Add($"{nameof(AuditHook)} {envelope.Message.GetType().Name}");
            return Task.CompletedTask;
        }
    }
}
