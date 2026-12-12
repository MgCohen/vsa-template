namespace Composition.Tests.Pipeline;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;

public sealed class BroadcastTests {
    [Test]
    public async Task A_throw_in_one_event_handler_does_not_stop_the_next_handlers() {
        using var services = Services(typeof(ThrowingPing), typeof(CountingPing));

        var result = await Publish(services, new Pinged());

        Assert.That(services.GetRequiredService<PingLog>().Lines, Is.EqualTo(new[] { "throwing", "counting" }));
        Assert.That(result.Error?.Message, Does.StartWith("ThrowingPing failed: broken"));
        Assert.That(result.Envelope?.HandlerExceptions.Single().StackTrace, Does.Contain(nameof(ThrowingPing)));
    }

    [Test]
    public async Task The_pipeline_of_the_event_runs_before_the_pipeline_of_its_base() {
        using var services = Services(typeof(AuditPing), typeof(CountingPing));

        var result = await Publish(services, new Pinged());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(services.GetRequiredService<PingLog>().Lines, Is.EqualTo(new[] { "counting", "audit" }));
    }

    [Test]
    public void A_cancelled_publish_stops_the_handlers() {
        using var services = Services(typeof(CancelledPing), typeof(CountingPing));
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        Assert.That(() => Publish(services, new Pinged(), cancelled.Token),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(services.GetRequiredService<PingLog>().Lines, Is.Empty);
    }

    static ServiceProvider Services(params Type[] handlers) {
        var services = new ServiceCollection();
        services.AddSingleton(new AppTypes(new FixedModules()));
        services.AddSingleton<PingLog>();
        services.AddEventHandlers();
        services.AddPipeline(new PipelineBuilder<Pinged>().Handlers(handlers));
        return services.BuildServiceProvider();
    }

    static Task<Result<Unit>> Publish(IServiceProvider services, Pinged pinged, CancellationToken ct = default) =>
        services.GetRequiredService<IBus>().Publish(pinged, ct);

    public sealed record Pinged : IntegrationEvent;

    public sealed class PingLog {
        public List<string> Lines { get; } = [];
    }

    sealed class ThrowingPing(PingLog log) : IntegrationEventHandler<Pinged> {
        public override Task<Result<Unit>> HandleAsync(IEnvelope<Pinged> envelope) {
            log.Lines.Add("throwing");
            throw new InvalidOperationException("broken");
        }
    }

    sealed class CountingPing(PingLog log) : IntegrationEventHandler<Pinged> {
        public override Task<Result<Unit>> HandleAsync(IEnvelope<Pinged> envelope) {
            log.Lines.Add("counting");
            return Task.FromResult<Result<Unit>>(Unit.Value);
        }
    }

    sealed class CancelledPing(PingLog log) : IntegrationEventHandler<Pinged> {
        public override Task<Result<Unit>> HandleAsync(IEnvelope<Pinged> envelope) {
            envelope.Cancellation.ThrowIfCancellationRequested();
            log.Lines.Add("cancelled");
            return Task.FromResult<Result<Unit>>(Unit.Value);
        }
    }

    sealed class AuditPing(PingLog log) : IIntegrationEventHandler<IntegrationEvent> {
        public TriggerScope? Scope => TriggerScope.EachPublish;

        public int Priority => 0;

        public Task<Result<Unit>> HandleAsync(IEnvelope<IntegrationEvent> envelope) {
            log.Lines.Add("audit");
            return Task.FromResult<Result<Unit>>(Unit.Value);
        }
    }
}
