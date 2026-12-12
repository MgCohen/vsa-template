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
        services.AddSingleton(new AppTypes(new FixedModules(), typeof(EventPipelineTests).Assembly));
        services.AddSingleton<EventLog>();
        services.AddEventHandlers();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Heard());

        Assert.That(provider.GetRequiredService<EventLog>().Lines, Is.EqualTo(new[] { "handler" }));
    }

    public sealed class EventLog {
        public List<string> Lines { get; } = [];
    }

    public sealed record Heard : IntegrationEvent;

    public sealed class Listener(EventLog log) : IIntegrationEventHandler<Heard> {
        public TriggerScope? Scope => TriggerScope.EachPublish;

        public int Priority => 0;

        public Task<Result> HandleAsync(IEnvelope<Heard> envelope) {
            log.Lines.Add("handler");
            return Task.FromResult(Result.Success);
        }
    }
}
