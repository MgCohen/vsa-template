namespace Framework.Tests.Host;

using System.Collections.Concurrent;
using Cached;
using Gauges;
using Gauges.Domain.Shared;
using Gauges.Presenters;
using Gauges.Slices.ReadGauge;
using Microsoft.Extensions.DependencyInjection;
using Shelf;
using Shelf.Presenters;
using Signals;
using Signals.Presenters;
using Signals.Slices.Ring;
using Umpire.Markers;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;
using Umpire.Vsa.Presenters;

public sealed class PresenterEventTests {
    [Test]
    public void OnlyThePresentersOfTheModulesAreRegisteredEachOneTime() {
        var registrations = WebApps.OnTestServer(new SignalsModule(), new ShelfModule()).Registrations();

        Assert.That(registrations.Count(s => s.ServiceType == typeof(BellPresenter)), Is.EqualTo(1));
        Assert.That(registrations.Count(s => s.ServiceType == typeof(ShelfPresenter)), Is.EqualTo(1));
        Assert.That(registrations.Count(s => s.ServiceType == typeof(Presenter)), Is.EqualTo(2));
        Assert.That(registrations.Any(s => s.ServiceType.Assembly == typeof(OpenPresenter<>).Assembly), Is.False);
    }

    [Test]
    public void TheModuleScanRegistersTheEventHandlerAndNotThePresenterOrTheHelperClass() {
        var registrations = WebApps.OnTestServer(new SignalsModule()).Registrations();

        Assert.That(registrations.Any(s => s.ServiceType != typeof(RingLog) && s.ImplementationType == typeof(RingLog)),
            Is.False);
        Assert.That(registrations.Where(s => s.ImplementationType == typeof(BellPresenter)).Select(s => s.ServiceType),
            Is.EqualTo(new[] { typeof(BellPresenter) }));
        Assert.That(registrations.Any(s => s.ServiceType == typeof(IIntegrationEventHandler<Rang>)), Is.False);
        Assert.That(registrations.Count(s => s.ServiceType == typeof(IntegrationEventHandler<Rang>)), Is.EqualTo(1));
    }

    [Test]
    public void AnOpenPresenterIsClosedForEachTypeArgument() {
        var registrations = WebApps.OnTestServer(new GaugesModule()).Registrations();

        Assert.That(registrations.Count(s => s.ServiceType == typeof(GaugePresenter<Fuel>)), Is.EqualTo(1));
        Assert.That(registrations.Count(s => s.ServiceType == typeof(GaugePresenter<Heat>)), Is.EqualTo(1));
    }

    [Test]
    public async Task EachClosedPresenterOfAnOpenPresenterGetsTheEvent() {
        using var app = await WebApps.OnTestServer(new GaugesModule()).Start();
        using var scope = app.Services.CreateScope();

        await Publish(scope, new GaugeRead(7));

        Assert.That(scope.ServiceProvider.GetRequiredService<GaugePresenter<Fuel>>().Last, Is.EqualTo(7));
        Assert.That(scope.ServiceProvider.GetRequiredService<GaugePresenter<Heat>>().Last, Is.EqualTo(7));
    }

    [Test]
    public void APresenterWithALifetimeOtherThanScopedStopsTheStart() {
        var start = WebApps.OnTestServer(new CachedModule());

        Assert.That(() => start.Registrations(),
            Throws.InvalidOperationException.With.Message.Contains("Cached.Presenters.CachedPresenter")
                .And.Message.Contains("Singleton"));
    }

    [Test]
    public async Task APresenterGetsTheEventAfterItsHandlersWithNoView() {
        using var app = await Start();
        using var scope = app.Services.CreateScope();
        var presenter = scope.ServiceProvider.GetRequiredService<BellPresenter>();
        var changed = 0;
        presenter.Changed += () => changed++;

        await Publish(scope, "door");

        Assert.That(app.Services.GetRequiredService<RingLog>().Bells, Is.EqualTo(new[] { "door" }));
        Assert.That(presenter.Last, Is.EqualTo("door"));
        Assert.That(changed, Is.EqualTo(1));
    }

    [Test]
    public async Task TheEventReachesThePresenterOfThePublishingScopeOnly() {
        using var app = await Start();
        using var first = app.Services.CreateScope();
        using var second = app.Services.CreateScope();
        var one = first.ServiceProvider.GetRequiredService<BellPresenter>();
        var two = second.ServiceProvider.GetRequiredService<BellPresenter>();

        await Publish(first, "door");

        Assert.That(one.Last, Is.EqualTo("door"));
        Assert.That(two.Last, Is.Null);
    }

    [Test]
    public async Task TheEventReachesThePresenterOfEachJoinedScopeAndItsHandlerRunsOneTime() {
        using var app = await Start();
        using var first = app.Services.CreateScope();
        using var second = app.Services.CreateScope();
        first.ServiceProvider.JoinRouter();
        second.ServiceProvider.JoinRouter();
        var one = first.ServiceProvider.GetRequiredService<BellPresenter>();
        var two = second.ServiceProvider.GetRequiredService<BellPresenter>();
        var changedOne = 0;
        var changedTwo = 0;
        var reachedOne = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reachedTwo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        one.Changed += () => { Interlocked.Increment(ref changedOne); reachedOne.TrySetResult(); };
        two.Changed += () => { Interlocked.Increment(ref changedTwo); reachedTwo.TrySetResult(); };

        await Publish(first, "door");

        await Task.WhenAll(reachedOne.Task, reachedTwo.Task).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(one.Last, Is.EqualTo("door"));
        Assert.That(two.Last, Is.EqualTo("door"));
        Assert.That(changedOne, Is.EqualTo(1));
        Assert.That(changedTwo, Is.EqualTo(1));
        Assert.That(app.Services.GetRequiredService<RingLog>().Bells, Is.EqualTo(new[] { "door" }));
    }

    [Test]
    public async Task InJoinedScopesTheEventHooksThatAreNotPresentersRunOneTimeInTheEventPipeline() {
        using var app = await Start();
        using var first = app.Services.CreateScope();
        using var second = app.Services.CreateScope();
        first.ServiceProvider.JoinRouter();
        second.ServiceProvider.JoinRouter();
        var two = second.ServiceProvider.GetRequiredService<BellPresenter>();
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        two.Changed += () => reached.TrySetResult();

        await Publish(first, "door");

        await reached.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var log = app.Services.GetRequiredService<RingLog>();
        Assert.That(log.Bells, Is.EqualTo(new[] { "door" }));
        Assert.That(log.Hooks, Is.EqualTo(new[] { "silence:door", "chime:door:Accepted" }));
        Assert.That(first.ServiceProvider.GetRequiredService<BellPresenter>().Last, Is.EqualTo("door"));
        Assert.That(two.Last, Is.EqualTo("door"));
    }

    [Test]
    public async Task AnEventThatAHookRejectsReachesNoOtherJoinedScope() {
        using var app = await Start();
        using var first = app.Services.CreateScope();
        using var second = app.Services.CreateScope();
        first.ServiceProvider.JoinRouter();
        second.ServiceProvider.JoinRouter();
        var two = second.ServiceProvider.GetRequiredService<BellPresenter>();
        var bells = new ConcurrentQueue<string?>();
        var door = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        two.Changed += () => {
            bells.Enqueue(two.Last);
            if (two.Last == "door") {
                door.TrySetResult();
            }
        };

        await Publish(first, "silent");
        await Publish(first, "door");

        await door.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(bells, Is.EqualTo(new[] { "door" }));
    }

    [Test]
    public async Task ThePublishMakesAPresenterThatDoesNotExistYetInItsScope() {
        using var app = await Start();
        using var scope = app.Services.CreateScope();

        await Publish(scope, "door");

        Assert.That(scope.ServiceProvider.GetRequiredService<BellPresenter>().Last, Is.EqualTo("door"));
    }

    [Test]
    public async Task APresenterDoesNotGetAnEventThatAHookRejects() {
        using var app = await Start();
        using var scope = app.Services.CreateScope();

        await Publish(scope, "silent");

        Assert.That(scope.ServiceProvider.GetRequiredService<BellPresenter>().Last, Is.Null);
    }

    static Task Publish(IServiceScope scope, string bell) => Publish(scope, new Rang(bell));

    static Task Publish(IServiceScope scope, IntegrationEvent published) =>
        scope.ServiceProvider.GetRequiredService<IBus>().Publish(published, CancellationToken.None);

    static Task<WebRun> Start() => WebApps.OnTestServer(new SignalsModule()).Start();

    sealed class OpenPresenter<T>() : Presenter(null!);

    [AutoClose]
    readonly record struct OpenPresenterArgument;
}
