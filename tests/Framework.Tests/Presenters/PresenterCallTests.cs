namespace Framework.Tests.Presenters;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Contracts.Events;
using Umpire.Vsa.Handlers.Events;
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

    static ServiceProvider Services() {
        var services = new ServiceCollection();
        services.AddSingleton(new AppTypes(new FixedModules()));
        services.AddScoped<BeepPresenter>();
        services.AddEventHandlers();
        services.AddPresenters(new AppTypes(new FixedModules()));
        services.AddPipeline(new PipelineBuilder<Beeped>().Handlers(typeof(BeepPresenter)).CallsEventHandlers());
        return services.BuildServiceProvider();
    }

    public sealed record Beeped(int By) : IntegrationEvent;

    public sealed class BeepPresenter() : Presenter(null!), IIntegrationEventHandler<Beeped> {
        public int Beeps { get; private set; }

        public Task<Result<Unit>> HandleAsync(IEnvelope<Beeped> envelope) {
            if (envelope.Message.By == 0) {
                throw new InvalidOperationException("broken");
            }
            if (envelope.Message.By < 0) {
                return Task.FromResult<Result<Unit>>(new Error("beep.negative", "Negative."));
            }
            Beeps += envelope.Message.By;
            return Task.FromResult<Result<Unit>>(Unit.Value);
        }
    }
}
