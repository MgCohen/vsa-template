namespace Composition.Tests.Bus.Settings;

using Composition.Tests.Bus.Scoped;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class DefaultPipelineTests {
    [Test]
    public async Task The_default_pipeline_runs_after_a_reached_pipeline_of_a_negative_priority() {
        using var services = ThrowStopTests.Services(s => s.AddPipeline(
            new PipelineBuilder<Fare>().Where<IHandler, IFareSeen>().SetPriority(-1)));

        var result = await Bus(services).Publish(new Fare());

        Assert.That(result.Value, Is.EqualTo(9));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "fare:seen", "fare:respond" }));
    }

    [Test]
    public async Task The_default_pipeline_of_the_consumer_runs_last_also_with_a_higher_priority() {
        using var services = ThrowStopTests.Services(s => s
            .AddDefaultPipeline(new PipelineBuilder<IMessage>().SetPriority(5))
            .AddPipeline(new PipelineBuilder<Fare>().Where<IHandler, IFareSeen>()));

        await Bus(services).Publish(new Fare());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "fare:seen", "fare:respond" }));
    }

    [Test]
    public async Task A_responder_only_in_the_default_pipeline_runs_the_behaviours_of_the_message_again() {
        using var services = ThrowStopTests.Services(s => s.AddPipeline(new PipelineBuilder<Ride>().Where<IHandler, IRideSeen>()));

        await Bus(services).Publish(new Ride());

        Assert.That(LinesOf(services).Count(line => line == "check"), Is.EqualTo(2));
        Assert.That(LinesOf(services).Count(line => line == "pipe"), Is.EqualTo(2));
        Assert.That(LinesOf(services).Count(line => line == "each"), Is.EqualTo(2));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "pipe", "check", "each", "ride:seen", "pipe", "check", "each", "ride:respond" }));
    }

    static IBus Bus(ServiceProvider services) => services.CreateScope().ServiceProvider.GetRequiredService<IBus>();

    static List<string> LinesOf(ServiceProvider services) => services.GetRequiredService<ScopeLines>().Lines;
}
