namespace Bus.Tests.Scopes.Triggers;

using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class TriggerScopeTests {
    static readonly object[] hookScopes = [
        new object[] { TriggerScope.EachHandler, new[] { "a", "hook", "b", "hook", "c", "hook" } },
        new object[] { TriggerScope.EachPipeline, new[] { "a", "b", "hook", "c", "hook" } },
        new object[] { TriggerScope.EachPublish, new[] { "a", "b", "c", "hook" } },
    ];

    [TestCaseSource(nameof(hookScopes))]
    public async Task T1_an_after_hook_runs_by_its_trigger_scope(TriggerScope scope, string[] expected) {
        await using var bus = TestBus.Start(new TriggerModule(scope),
            new PipelineBuilder<IHit>(),
            new PipelineBuilder<Hit>().Where<IHandler, IFirst>());

        var result = await bus.Publish(new Hit());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(expected));
    }

    [Test]
    public async Task T2_a_validator_a_before_hook_and_an_after_hook_with_no_scope_run_around_each_handler() {
        await using var bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Strike>());

        var result = await bus.Publish(new Strike());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "validate", "before", "a", "after", "validate", "before", "b", "after" }));
    }

    [Test]
    public async Task T3_a_handler_runs_one_time_in_its_nearest_pipeline_whatever_scope_it_gives() {
        await using var bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<IZap>(), new PipelineBuilder<Zap>());

        var result = await bus.Publish(new Zap());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "zap", "wide" }));
    }

    [Test]
    public async Task T4_the_builder_scope_applies_to_validators_and_hooks_with_no_scope_and_a_behaviour_scope_wins() {
        await using var bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Mark>().Scope(TriggerScope.EachPipeline));

        var result = await bus.Publish(new Mark());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "validate", "a", "each", "b", "each", "pipeline" }));
    }

    [Test]
    public async Task T5_a_validator_with_a_wide_scope_runs_before_a_before_hook_of_the_same_scope() {
        await using var bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Gate>());

        var result = await bus.Publish(new Gate());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] {
            "validate:publish", "before:publish", "validate:pipeline", "before:pipeline",
            "before:handler", "a", "before:handler", "b" }));
    }

    [Test]
    public async Task T6_behaviours_run_by_priority_and_with_one_priority_by_the_type_chain() {
        await using var bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Tick>());

        var result = await bus.Publish(new Tick());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] {
            "p5", "near", "wide", "r3", "after:near", "after:wide", "r0", "after:near", "after:wide" }));
    }

    [Test]
    public async Task T7_an_after_hook_of_each_handler_gets_the_result_of_its_handler_and_of_each_pipeline_the_local_outcome() {
        await using var bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Bolt>());

        var result = await bus.Publish(new Bolt());

        Assert.That(result.Error, Is.EqualTo(new Error("bolt.failed", "The bolt failed.")));
        Assert.That(bus.Lines, Is.EqualTo(new[] {
            "fail", "handler:bolt.failed", "ok", "handler:Success", "pipeline:bolt.failed" }));
    }

    [Test]
    public async Task T7_an_after_hook_of_each_pipeline_gets_its_local_outcome_and_of_each_publish_the_result_of_the_publish() {
        await using var bus = TestBus.Start(new TriggerModule(),
            new PipelineBuilder<IAsk>().SetPriority(1),
            new PipelineBuilder<Ask>().Where<IHandler, IAudit>());

        var result = await bus.Publish(new Ask());

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "pipeline:4", "pipeline:audit.down", "publish:4" }));
    }
}
