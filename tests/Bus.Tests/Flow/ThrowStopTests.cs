namespace Bus.Tests.Flow.ThrowStops;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class ThrowStopTests {
    [Test]
    public async Task F5_Handler_is_the_default_of_the_bus_and_puts_the_throw_of_a_reaction_in_the_pipeline_result() {
        await using var bus = TestBus.Start([new ThrowModule()], Pipeline<IFirst>(null).SetPriority(1), Pipeline<ISecond>(null));

        var result = await bus.Publish(new Blast());

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:after", "first:outcome:BreakFirst failed: first broke", "respond" }));
    }

    [Test]
    public async Task F5_Handler_on_a_pipeline_wins_over_Publish_on_the_bus() {
        await using var bus = TestBus.Start(
            [new ThrowModule()],
            services => services.StopOnThrow(ThrowStop.Publish),
            Pipeline<IFirst>(ThrowStop.Handler).SetPriority(1),
            Pipeline<ISecond>(ThrowStop.Handler));

        var result = await bus.Publish(new Blast());

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:after", "first:outcome:BreakFirst failed: first broke", "respond" }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task F5_LocalRun_stops_the_pipeline_of_a_reaction_throw_and_a_responder_in_another_pipeline_gives_the_value(bool onBus) {
        await using var bus = Start(ThrowStop.LocalRun, onBus);

        var result = await bus.Publish(new Blast());

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:outcome:BreakFirst failed: first broke", "respond" }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task F5_Publish_stops_the_publish_at_a_reaction_throw_and_the_throw_goes_to_the_caller(bool onBus) {
        await using var bus = Start(ThrowStop.Publish, onBus);

        var thrown = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Publish(new Blast()));

        Assert.That(thrown!.Message, Is.EqualTo("first broke"));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:outcome:first broke" }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task F5_LocalRun_stops_the_pipeline_of_a_responder_throw_and_a_typed_after_hook_and_the_publish_get_the_fault(bool onBus) {
        await using var bus = StartCrack(ThrowStop.LocalRun, onBus);

        var result = await bus.Publish(new Crack());

        Assert.That(result.Error, Is.EqualTo(new Error("Fault", "BreakResponder failed: responder broke")));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "crack:seen", "crack:typed:Fault" }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task F5_Publish_gives_a_responder_throw_to_the_caller(bool onBus) {
        await using var bus = StartCrack(ThrowStop.Publish, onBus);

        var thrown = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Publish(new Crack()));

        Assert.That(thrown!.Message, Is.EqualTo("responder broke"));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "crack:seen", "crack:typed:Fault" }));
    }

    [Test]
    public async Task F5_LocalRun_gives_the_fault_result_to_the_caller_of_a_message_with_only_reactions() {
        await using var bus = TestBus.Start(new ThrowModule(), new PipelineBuilder<Quake>().StopOnThrow(ThrowStop.LocalRun));

        var result = await bus.Publish(new Quake());

        Assert.That(result.Error, Is.EqualTo(new Error("Fault", "BreakQuake failed: quake broke")));
        Assert.That(bus.Lines, Is.Empty);
    }

    [Test]
    public async Task F5_the_default_pipeline_uses_the_setting_of_the_bus() {
        await using var bus = TestBus.Start([new ThrowModule()], services => services.StopOnThrow(ThrowStop.Publish));

        var thrown = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Publish(new Rumble()));

        Assert.That(thrown!.Message, Is.EqualTo("rumble broke"));
        Assert.That(bus.Lines, Is.Empty);
    }

    [Test]
    public async Task F5_a_pipeline_that_Build_makes_uses_the_setting_of_the_bus() {
        await using var bus = TestBus.Start([new ThrowModule()], services => services.StopOnThrow(ThrowStop.Publish));
        var pipeline = new PipelineBuilder<Rumble>().Build(bus.Services);

        var thrown = Assert.ThrowsAsync<InvalidOperationException>(() => pipeline.SendAsync(new Rumble()));

        Assert.That(thrown!.Message, Is.EqualTo("rumble broke"));
        Assert.That(bus.Lines, Is.Empty);
    }

    static TestBus Start(ThrowStop stop, bool onBus) =>
        TestBus.Start(
            [new ThrowModule()],
            services => StopOnBus(services, stop, onBus),
            Pipeline<IFirst>(onBus ? null : stop).SetPriority(1),
            Pipeline<ISecond>(onBus ? null : stop));

    static TestBus StartCrack(ThrowStop stop, bool onBus) =>
        TestBus.Start(
            [new ThrowModule()],
            services => StopOnBus(services, stop, onBus),
            Pipeline<IFirst>(onBus ? null : stop).SetPriority(1),
            Pipeline<IBroken>(onBus ? null : stop));

    static void StopOnBus(IServiceCollection services, ThrowStop stop, bool onBus) {
        if (onBus) {
            services.StopOnThrow(stop);
        }
    }

    static PipelineBuilder Pipeline<TMarker>(ThrowStop? stop) where TMarker : class {
        var pipeline = new PipelineBuilder<IBlast>().Where<IBehaviour, TMarker>();
        return stop is { } setting ? pipeline.StopOnThrow(setting) : pipeline;
    }
}
