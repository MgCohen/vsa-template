namespace Bus.Tests.Model {
    using Bus.Tests.Model.M1;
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
        public async Task M1_the_bus_routes_one_publish_to_each_reached_pipeline_and_gives_one_result() {
            await using var bus = TestBus.Start(
                new M1Module(),
                new PipelineBuilder<IWideRouted>().Runner<WideRunner>(),
                new PipelineBuilder<Routed>().Runner<NarrowRunner>());

            Result<string> result = await bus.Publish(new Routed());

            Assert.That(result.Value, Is.EqualTo("RoutedResponder"));
            Assert.That(bus.Lines, Is.EqualTo(new[] { "NarrowRunner", "RoutedResponder", "WideRunner", "WideRoutedReaction" }));
        }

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
        public async Task M3_a_command_and_a_request_have_a_response_and_an_event_is_a_message_with_no_response() {
            await using var bus = TestBus.Start(new M3Module());

            Result<int> added = await bus.Publish(new Added(2));
            Result<Answer> asked = await bus.Publish(new Asked("two"));
            Result rang = await bus.Publish(new Rang());

            Assert.That(typeof(IMessage<int>).IsAssignableFrom(typeof(Added)), Is.True);
            Assert.That(typeof(IMessage<Answer>).IsAssignableFrom(typeof(Asked)), Is.True);
            Assert.That(asked.Value, Is.EqualTo(new Answer("two")));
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
        public async Task M7_a_hook_of_a_wide_type_runs_one_time_after_all_handlers_of_each_publish_of_that_type() {
            await using var bus = TestBus.Start(new M7Module(), new PipelineBuilder<IAudited>());

            await bus.Publish(new Paid());
            await bus.Publish(new Shipped());

            Assert.That(bus.Lines.Take(2), Is.EquivalentTo(new[] { "PaidReaction", "SecondPaidReaction" }));
            Assert.That(bus.Lines.Skip(2), Is.EqualTo(new[] { "AuditHook Paid", "ShippedReaction", "AuditHook Shipped" }));
        }
    }
}
