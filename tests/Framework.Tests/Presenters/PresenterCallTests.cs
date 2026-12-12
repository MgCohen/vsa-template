namespace Framework.Tests.Presenters;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;
using Umpire.Vsa.Presenters;

public sealed class PresenterCallTests {
    [Test]
    public async Task APresenterGetsTheEventOfItsScopeAndRaisesChangedOneTime() {
        using var services = Services();
        using var scope = services.CreateScope();
        var presenter = scope.ServiceProvider.GetRequiredService<BeepPresenter>();
        var changed = 0;
        presenter.Changed += () => changed++;

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Beeped(1));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(presenter.Beeps, Is.EqualTo(1));
        Assert.That(changed, Is.EqualTo(1));
    }

    [Test]
    public async Task AHandlerWithAnErrorResultRaisesChanged() {
        using var services = Services();
        using var scope = services.CreateScope();
        var presenter = scope.ServiceProvider.GetRequiredService<BeepPresenter>();
        var changed = 0;
        presenter.Changed += () => changed++;

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Beeped(-1));

        Assert.That(result.Error?.Code, Is.EqualTo("beep.negative"));
        Assert.That(changed, Is.EqualTo(1));
    }

    [Test]
    public async Task AHandlerThatThrowsRaisesNoChanged() {
        using var services = Services();
        using var scope = services.CreateScope();
        var presenter = scope.ServiceProvider.GetRequiredService<BeepPresenter>();
        var changed = 0;
        presenter.Changed += () => changed++;

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Beeped(0));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(changed, Is.Zero);
    }

    [Test]
    public void APresenterGoesToThePresenterPipelineAndAnEventHandlerToTheEventPipeline() {
        using var services = Services();
        List<Pipeline> pipelines = [.. services.GetServices<PipelineDefinition>().Select(d => new Pipeline(d, services, []))];
        var fallback = new Pipeline(PipelineDefinition.Default(), services, []);

        var presenterOwner = HandlerPlacement.OwnerOf(typeof(BeepPresenter), typeof(Beeped), pipelines, fallback);
        var handlerOwner = HandlerPlacement.OwnerOf(typeof(BeepHandler), typeof(Beeped), pipelines, fallback);

        Assert.That(pipelines, Has.Count.EqualTo(2));
        Assert.That(presenterOwner.Definition.AcrossScopes, Is.True);
        Assert.That(handlerOwner.Definition.AcrossScopes, Is.False);
        Assert.That(handlerOwner.Message, Is.EqualTo(typeof(IntegrationEvent)));
    }

    static ServiceProvider Services() {
        var services = new ServiceCollection();
        var types = new AppTypes(new FixedModules(new BeepModule()));
        services.AddSingleton(types);
        services.AddScoped<BeepPresenter>();
        services.AddEventHandlers();
        services.AddPresenters(types);
        return services.BuildServiceProvider();
    }

    public sealed record Beeped(int By) : IntegrationEvent;

    public sealed class BeepModule : Module;

    public sealed class BeepHandler : IntegrationEventHandler<Beeped> {
        public override Task<Result> HandleAsync(IEnvelope<Beeped> envelope) => Done;
    }

    public sealed class BeepPresenter() : Presenter(null!), IIntegrationEventHandler<Beeped> {
        public int Beeps { get; private set; }

        public Task<Result> HandleAsync(IEnvelope<Beeped> envelope) {
            if (envelope.Message.By == 0) {
                throw new InvalidOperationException("broken");
            }
            if (envelope.Message.By < 0) {
                return Show(new Error("beep.negative", "Negative."));
            }
            Beeps += envelope.Message.By;
            return Show();
        }
    }
}
