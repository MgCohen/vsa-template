namespace Composition.Tests.Bus;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;

public sealed class EventPipelineTests {
    [Test]
    public async Task A_handler_of_the_event_interface_runs_in_the_event_pipeline() {
        var services = new ServiceCollection();
        services.AddSingleton(new AppTypes(new FixedModules()));
        services.AddSingleton<EventLog>();
        services.AddEventHandlers();
        services.AddPipelineStep<SeenStep>();
        services.AddPipelineStep<DoneStep>();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();
        bus.Subscribe(new Listener(provider.GetRequiredService<EventLog>()));

        await bus.Publish(new Heard());

        Assert.That(provider.GetRequiredService<EventLog>().Lines, Is.EqualTo(new[] { "seen", "handler", "done" }));
    }

    public sealed class EventLog {
        public List<string> Lines { get; } = [];
    }

    public sealed record Heard : IntegrationEvent;

    public sealed class SeenStep(EventLog log) : BeforeStep<IntegrationEvent> {
        public override Task<IntegrationEvent> BeforeAsync(IEnvelope<IntegrationEvent> envelope) {
            log.Lines.Add("seen");
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class DoneStep(EventLog log) : AfterStep<IntegrationEvent> {
        public override Task AfterAsync(IEnvelope<IntegrationEvent> envelope) {
            log.Lines.Add("done");
            return Task.CompletedTask;
        }
    }

    sealed class Listener(EventLog log) : IIntegrationEventHandler<Heard> {
        public TriggerScope? Scope => TriggerScope.EachPublish;

        public int Priority => 0;

        public Task<Result<Unit>> HandleAsync(IEnvelope<Heard> envelope) {
            log.Lines.Add("handler");
            return Task.FromResult<Result<Unit>>(Unit.Value);
        }
    }
}
