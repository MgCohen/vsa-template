namespace Composition.Tests.Pipeline;

using Microsoft.Extensions.DependencyInjection;
using Signals;
using Signals.Slices.Ring;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;

public sealed class EventHookTests {
    [Test]
    public async Task The_event_hooks_run_around_the_event_handler_and_again_around_the_presenter() {
        using var host = new TestApp(new SignalsModule()).Build();
        await using var scope = host.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>()
            .Publish(new Rang("door"), default);

        var log = host.Services.GetRequiredService<RingLog>();
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(log.Bells, Is.EqualTo(new[] { "door" }));
        Assert.That(log.Hooks, Is.EqualTo(new[] { "silence:door", "chime:door:Accepted", "silence:door", "chime:door:Accepted" }));
    }

    [Test]
    public async Task The_event_hooks_run_around_the_handler_of_a_narrow_pipeline_and_again_around_the_presenter() {
        using var host = new TestApp(new SignalsModule())
            .With(services => services.AddPipeline(new PipelineBuilder<Rang>()))
            .Build();
        await using var scope = host.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>()
            .Publish(new Rang("door"), default);

        var log = host.Services.GetRequiredService<RingLog>();
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(log.Bells, Is.EqualTo(new[] { "door" }));
        Assert.That(log.Hooks, Is.EqualTo(new[] { "silence:door", "chime:door:Accepted", "silence:door", "chime:door:Accepted" }));
    }

    [Test]
    public async Task A_Before_event_hook_rejects_the_event_before_the_handler() {
        using var host = new TestApp(new SignalsModule()).Build();
        await using var scope = host.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>()
            .Publish(new Rang("silent"), default);

        var log = host.Services.GetRequiredService<RingLog>();
        Assert.That(result.Error?.Code, Is.EqualTo("signals.silent"));
        Assert.That(result.Envelope?.State, Is.EqualTo(EnvelopeState.Rejected));
        Assert.That(log.Bells, Is.Empty);
        Assert.That(log.Hooks, Is.EqualTo(new[] { "silence:silent", "chime:silent:Rejected" }));
    }
}
