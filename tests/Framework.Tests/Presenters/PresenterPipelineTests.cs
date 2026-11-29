namespace Framework.Tests.Presenters;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Contracts.Events;
using Umpire.Vsa.Handlers.Events;
using Umpire.Vsa.Presenters;

public sealed class PresenterPipelineTests {
    [Test]
    public async Task APresenterOfTheOriginSessionGetsItsEventBeforeThePublishReturns() {
        using var services = Services([typeof(CountPresenter)]);
        using var scope = OpenSession(services);
        var presenter = scope.ServiceProvider.GetRequiredService<CountPresenter>();
        var changed = 0;
        presenter.Changed += () => changed++;

        await Publish(scope, new Counted(3), CancellationToken.None);

        Assert.That(presenter.Total, Is.EqualTo(3));
        Assert.That(changed, Is.EqualTo(1));
    }

    [Test]
    public async Task APresenterOfAnotherSessionGetsTheEventAfterThePublish() {
        using var services = Services([typeof(SlowPresenter)]);
        using var origin = OpenSession(services);
        using var other = OpenSession(services);
        var presenter = other.ServiceProvider.GetRequiredService<SlowPresenter>();

        var publish = Publish(origin, new Counted(1), CancellationToken.None);

        Assert.That(await Task.WhenAny(publish, Task.Delay(TimeSpan.FromSeconds(5))), Is.SameAs(publish));
        Assert.That(presenter.Handled, Is.Zero);
        presenter.Release();
        await Settle(services);
        Assert.That(presenter.Handled, Is.EqualTo(1));
    }

    [Test]
    public async Task TheDispatcherOfASessionRunsEachDeliveryToIt() {
        using var services = Services([typeof(CountPresenter)]);
        var dispatched = 0;
        using var scope = OpenSession(services, async work => {
            Interlocked.Increment(ref dispatched);
            await work();
        });
        var presenter = scope.ServiceProvider.GetRequiredService<CountPresenter>();

        await Publish(services, new Counted(2), CancellationToken.None);
        await Settle(services);

        Assert.That(presenter.Total, Is.EqualTo(2));
        Assert.That(dispatched, Is.EqualTo(1));
    }

    [Test]
    public async Task ADeliveryDoesNotMakeAPresenter() {
        using var services = Services([typeof(CountPresenter), typeof(OtherPresenter)]);
        using var scope = OpenSession(services);
        var other = scope.ServiceProvider.GetRequiredService<OtherPresenter>();

        await Publish(scope, new Counted(3), CancellationToken.None);

        Assert.That(scope.ServiceProvider.GetRequiredService<CountPresenter>().Total, Is.Zero);
        Assert.That(other.Seen, Is.Zero);
    }

    [Test]
    public async Task AScopeThatIsNotOpenGetsNothingAlsoFromItsOwnPublish() {
        using var services = Services([typeof(CountPresenter)]);
        using var scope = services.CreateScope();
        var presenter = scope.ServiceProvider.GetRequiredService<CountPresenter>();

        await Publish(scope, new Counted(3), CancellationToken.None);
        await Settle(services);

        Assert.That(presenter.Total, Is.Zero);
    }

    [Test]
    public async Task APresenterWithTwoEventsGetsEachOne() {
        using var services = Services([typeof(TwoEventsPresenter)]);
        using var scope = OpenSession(services);
        var presenter = scope.ServiceProvider.GetRequiredService<TwoEventsPresenter>();
        var changed = 0;
        presenter.Changed += () => changed++;

        await Publish(scope, new Counted(4), CancellationToken.None);
        await Publish(scope, new Other(), CancellationToken.None);

        Assert.That(presenter.Total, Is.EqualTo(4));
        Assert.That(presenter.Others, Is.EqualTo(1));
        Assert.That(changed, Is.EqualTo(2));
    }

    [Test]
    public async Task AFailedHandlerStillRaisesChanged() {
        using var services = Services([typeof(ErrorPresenter)]);
        using var scope = OpenSession(services);
        var changed = 0;
        scope.ServiceProvider.GetRequiredService<ErrorPresenter>().Changed += () => changed++;

        await Publish(scope, new Counted(1), CancellationToken.None);

        Assert.That(changed, Is.EqualTo(1));
    }

    [Test]
    public async Task TheEnvelopeHasTheServicesOfTheSession() {
        using var services = Services([typeof(CountPresenter)]);
        using var scope = OpenSession(services);
        var presenter = scope.ServiceProvider.GetRequiredService<CountPresenter>();
        using var request = services.CreateScope();

        await Publish(request, new Counted(1), CancellationToken.None);
        await Settle(services);

        Assert.That(presenter.Services, Is.SameAs(scope.ServiceProvider));
    }

    [Test]
    public async Task APresenterWithNoHandlerForTheEventGetsNothing() {
        using var services = Services([typeof(CountPresenter)]);
        using var scope = OpenSession(services);
        var presenter = scope.ServiceProvider.GetRequiredService<CountPresenter>();
        var changed = 0;
        presenter.Changed += () => changed++;

        await Publish(scope, new Other(), CancellationToken.None);

        Assert.That(changed, Is.Zero);
    }

    [Test]
    public async Task ASessionAfterItsEndGetsNothing() {
        using var services = Services([typeof(CountPresenter)]);
        var scope = OpenSession(services);
        var presenter = scope.ServiceProvider.GetRequiredService<CountPresenter>();
        scope.Dispose();

        await Publish(services, new Counted(3), CancellationToken.None);
        await Settle(services);

        Assert.That(presenter.Total, Is.Zero);
        Assert.That(services.GetRequiredService<Sessions>().Count, Is.Zero);
    }

    [Test]
    public async Task AFailedHandlerDoesNotStopTheNextOne() {
        using var services = Services([typeof(BrokenPresenter), typeof(ErrorPresenter), typeof(CountPresenter)]);
        using var scope = OpenSession(services);
        scope.ServiceProvider.GetRequiredService<BrokenPresenter>();
        scope.ServiceProvider.GetRequiredService<ErrorPresenter>();
        var counter = scope.ServiceProvider.GetRequiredService<CountPresenter>();

        await Publish(scope, new Counted(2), CancellationToken.None);

        Assert.That(counter.Total, Is.EqualTo(2));
    }

    [Test]
    public async Task ThePublishWaitsForThePresentersOfItsOwnIdleSession() {
        using var services = Services([typeof(SlowPresenter)]);
        using var scope = OpenSession(services);
        var presenter = scope.ServiceProvider.GetRequiredService<SlowPresenter>();

        var publish = Publish(scope, new Counted(1), CancellationToken.None);
        await presenter.Started.Task;
        Assert.That(publish.IsCompleted, Is.False);
        presenter.Release();
        await publish;

        Assert.That(presenter.Handled, Is.EqualTo(1));
    }

    [Test]
    public async Task TheEventsOfOneSessionRunOneAtATime() {
        using var services = Services([typeof(SlowPresenter)]);
        using var scope = OpenSession(services);
        var presenter = scope.ServiceProvider.GetRequiredService<SlowPresenter>();

        await Publish(services, new Counted(1), CancellationToken.None);
        await Publish(services, new Counted(1), CancellationToken.None);
        await presenter.Started.Task;
        presenter.Release();
        presenter.Release();
        await Settle(services);

        Assert.That(presenter.Handled, Is.EqualTo(2));
        Assert.That(presenter.MostAtOnce, Is.EqualTo(1));
    }

    [Test]
    public async Task APublishFromAHandlerInTheSameSessionRunsAfterTheCurrentEvent() {
        using var services = Services([typeof(PresenterWhoseRequestPublishes), typeof(OtherPresenter)]);
        using var scope = OpenSession(services);
        scope.ServiceProvider.GetRequiredService<PresenterWhoseRequestPublishes>();
        var other = scope.ServiceProvider.GetRequiredService<OtherPresenter>();

        var publish = Publish(scope, new Counted(1), CancellationToken.None);

        Assert.That(await Task.WhenAny(publish, Task.Delay(TimeSpan.FromSeconds(5))), Is.SameAs(publish));
        await Settle(services);
        Assert.That(other.Seen, Is.EqualTo(1));
    }

    [Test]
    public async Task TwoSessionsThatPublishToEachOtherDuringADeliveryDoNotWaitForEachOther() {
        using var services = Services([typeof(KnockPresenter), typeof(OtherPresenter)], s => s.AddSingleton<Meeting>());
        using var first = OpenSession(services);
        using var second = OpenSession(services);
        first.ServiceProvider.GetRequiredService<KnockPresenter>().Id = 1;
        second.ServiceProvider.GetRequiredService<KnockPresenter>().Id = 2;
        var firstOther = first.ServiceProvider.GetRequiredService<OtherPresenter>();
        var secondOther = second.ServiceProvider.GetRequiredService<OtherPresenter>();

        await Publish(services, new Knock(1), CancellationToken.None);
        await services.GetRequiredService<Meeting>().FirstArrived.Task;
        await Publish(services, new Knock(2), CancellationToken.None);
        await Settle(services);

        Assert.That(firstOther.Seen, Is.EqualTo(2));
        Assert.That(secondOther.Seen, Is.EqualTo(2));
    }

    [Test]
    public async Task APublishFromATaskThatAPresenterStartedWaitsForTheTurnOfTheSession() {
        using var services = Services(
            [typeof(SpawnPresenter), typeof(SlowOtherPresenter), typeof(TurnPresenter)], s => s.AddScoped<Turns>());
        using var scope = OpenSession(services);
        var spawner = scope.ServiceProvider.GetRequiredService<SpawnPresenter>();
        var slow = scope.ServiceProvider.GetRequiredService<SlowOtherPresenter>();
        var turn = scope.ServiceProvider.GetRequiredService<TurnPresenter>();
        await Publish(scope, new Counted(1), CancellationToken.None);

        await Publish(services, new Slow(), CancellationToken.None);
        await slow.Started.Task;
        spawner.Go.SetResult();
        await spawner.Spawned!;
        slow.Release();
        await Settle(services);

        Assert.That(turn.Seen, Is.EqualTo(1));
        Assert.That(scope.ServiceProvider.GetRequiredService<Turns>().MostAtOnce, Is.EqualTo(1));
    }

    [Test]
    public async Task ASessionThatEndsDuringTheDeliveryGetsNoMoreHandlersAndNoError() {
        var errors = new ErrorLog();
        using var services = Services([typeof(EndingPresenter), typeof(CountPresenter)], errors);
        var scope = OpenSession(services);
        var ending = scope.ServiceProvider.GetRequiredService<EndingPresenter>();
        var counter = scope.ServiceProvider.GetRequiredService<CountPresenter>();

        await Publish(services, new Counted(1), CancellationToken.None);
        await ending.Started.Task;
        scope.Dispose();
        ending.Release();
        await Settle(services);

        Assert.That(counter.Total, Is.Zero);
        Assert.That(errors.Count, Is.Zero);
    }

    [Test]
    public async Task AChangedListenerThatThrowsDoesNotStopTheQueueOrTheOtherSessions() {
        var errors = new ErrorLog();
        using var services = Services([typeof(SlowPresenter), typeof(CountPresenter)], errors);
        using var first = OpenSession(services);
        using var second = OpenSession(services);
        var slow = first.ServiceProvider.GetRequiredService<SlowPresenter>();
        slow.Changed += () => throw new InvalidOperationException("listener");
        second.ServiceProvider.GetRequiredService<SlowPresenter>().Release();
        second.ServiceProvider.GetRequiredService<SlowPresenter>().Release();
        var firstCount = first.ServiceProvider.GetRequiredService<CountPresenter>();
        var secondCount = second.ServiceProvider.GetRequiredService<CountPresenter>();

        await Publish(services, new Counted(1), CancellationToken.None);
        await slow.Started.Task;
        await Publish(services, new Counted(2), CancellationToken.None);
        slow.Release();
        slow.Release();
        await Settle(services);

        Assert.That(slow.Handled, Is.EqualTo(2));
        Assert.That(firstCount.Total, Is.EqualTo(3));
        Assert.That(secondCount.Total, Is.EqualTo(3));
        Assert.That(errors.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task TheLogHasTheExceptionOfAPresenterThatThrows() {
        var errors = new ErrorLog();
        using var services = Services([typeof(BrokenPresenter)], errors);
        using var scope = OpenSession(services);
        scope.ServiceProvider.GetRequiredService<BrokenPresenter>();

        await Publish(scope, new Counted(1), CancellationToken.None);

        Assert.That(errors.Exceptions, Has.Count.EqualTo(1));
        Assert.That(errors.Exceptions[0], Is.TypeOf<InvalidOperationException>().With.Message.EqualTo("broken"));
        Assert.That(errors.Exceptions[0].StackTrace, Does.Contain(nameof(BrokenPresenter)));
    }

    [Test]
    public async Task AHandlerThatThrowsRaisesNoChanged() {
        var errors = new ErrorLog();
        using var services = Services([typeof(BrokenPresenter)], errors);
        using var scope = OpenSession(services);
        var changed = 0;
        scope.ServiceProvider.GetRequiredService<BrokenPresenter>().Changed += () => changed++;

        await Publish(scope, new Counted(1), CancellationToken.None);

        Assert.That(changed, Is.Zero);
        Assert.That(errors.Exceptions.Select(e => e.Message), Is.EqualTo(new[] { "broken" }));
    }

    [Test]
    public async Task AHandlerWithAnErrorResultRaisesChanged() {
        using var services = Services([typeof(ErrorPresenter)]);
        using var scope = OpenSession(services);
        var changed = 0;
        scope.ServiceProvider.GetRequiredService<ErrorPresenter>().Changed += () => changed++;

        await Publish(scope, new Counted(1), CancellationToken.None);

        Assert.That(changed, Is.EqualTo(1));
    }

    [Test]
    public async Task ACancelledDeliveryRaisesNoChanged() {
        using var services = Services([typeof(CancelledPresenter)]);
        using var scope = OpenSession(services);
        var changed = 0;
        scope.ServiceProvider.GetRequiredService<CancelledPresenter>().Changed += () => changed++;
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Publish(scope, new Counted(1), cancelled.Token);

        Assert.That(changed, Is.Zero);
    }

    [Test]
    public async Task ACancelledDeliveryIsNotAnError() {
        var errors = new ErrorLog();
        using var services = Services([typeof(CancelledPresenter)], errors);
        using var scope = OpenSession(services);
        scope.ServiceProvider.GetRequiredService<CancelledPresenter>();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Publish(scope, new Counted(1), cancelled.Token);

        Assert.That(errors.Count, Is.Zero);
    }

    [Test]
    public void ASessionFromTheRootProviderThrows() {
        using var services = Services([typeof(CountPresenter)]);

        Assert.Throws<InvalidOperationException>(() => services.GetRequiredService<Session>());
    }

    static Task<Result<Unit>> Done => Task.FromResult<Result<Unit>>(Unit.Value);

    static ServiceProvider Services(Type[] presenters, ILogger<SessionRunner>? logger = null) =>
        Services(presenters, _ => { }, logger);

    static ServiceProvider Services(
        Type[] presenters, Action<IServiceCollection> more, ILogger<SessionRunner>? logger = null) {
        var services = new ServiceCollection();
        services.AddSingleton(new AppTypes(new FixedModules()));
        services.AddSingleton(logger ?? NullLogger<SessionRunner>.Instance);
        services.AddEventHandlers();
        services.AddSingleton<Sessions>();
        services.AddScoped<Session>();
        foreach (var presenter in presenters) {
            services.AddScoped(presenter);
        }
        services.AddPipeline(new PipelineBuilder<IntegrationEvent>()
            .Handlers(presenters).CallsPresenters().HandlersFrom<SessionPresenters>().Runner<SessionRunner>());
        more(services);
        services.TrackPresenters();
        return services.BuildServiceProvider();
    }

    static IServiceScope OpenSession(IServiceProvider services, Func<Func<Task>, Task>? dispatcher = null) {
        var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<Session>().Open(dispatcher);
        return scope;
    }

    static Task<Result<Unit>> Publish(IServiceProvider services, IntegrationEvent published, CancellationToken ct) =>
        services.GetRequiredService<IIntegrationEventPublisher>().PublishAsync(published, ct);

    static Task<Result<Unit>> Publish(IServiceScope scope, IntegrationEvent published, CancellationToken ct) =>
        Publish(scope.ServiceProvider, published, ct);

    static async Task Settle(IServiceProvider services) {
        var idle = services.GetRequiredService<Sessions>().IdleAsync();
        Assert.That(await Task.WhenAny(idle, Task.Delay(TimeSpan.FromSeconds(5))), Is.SameAs(idle));
    }

    sealed record Counted(int By) : IntegrationEvent;

    sealed record Other : IntegrationEvent;

    sealed record Knock(int Scope) : IntegrationEvent;

    sealed record Slow : IntegrationEvent;
    sealed class CountPresenter() : Presenter(null!), IIntegrationEventHandler<Counted> {
        public int Total { get; private set; }
        public IServiceProvider? Services { get; private set; }

        public Task<Result<Unit>> HandleAsync(IEnvelope<Counted> envelope) {
            Total += envelope.Message.By;
            Services = envelope.Services;
            return Done;
        }
    }

    sealed class TwoEventsPresenter() : Presenter(null!), IIntegrationEventHandler<Counted>, IIntegrationEventHandler<Other> {
        public int Total { get; private set; }
        public int Others { get; private set; }

        public Task<Result<Unit>> HandleAsync(IEnvelope<Counted> envelope) {
            Total += envelope.Message.By;
            return Done;
        }

        public Task<Result<Unit>> HandleAsync(IEnvelope<Other> envelope) {
            Others++;
            return Done;
        }
    }

    sealed class SlowPresenter() : Presenter(null!), IIntegrationEventHandler<Counted> {
        readonly SemaphoreSlim gate = new(0);
        int running;

        public int Handled { get; private set; }
        public int MostAtOnce { get; private set; }
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Release() => gate.Release();

        public async Task<Result<Unit>> HandleAsync(IEnvelope<Counted> envelope) {
            MostAtOnce = Math.Max(MostAtOnce, Interlocked.Increment(ref running));
            Started.TrySetResult();
            await gate.WaitAsync();
            Interlocked.Decrement(ref running);
            Handled++;
            return Unit.Value;
        }
    }

    sealed class BrokenPresenter() : Presenter(null!), IIntegrationEventHandler<Counted> {
        public Task<Result<Unit>> HandleAsync(IEnvelope<Counted> envelope) => throw new InvalidOperationException("broken");
    }

    sealed class ErrorPresenter() : Presenter(null!), IIntegrationEventHandler<Counted> {
        public Task<Result<Unit>> HandleAsync(IEnvelope<Counted> envelope) =>
            Task.FromResult<Result<Unit>>(new Error("broken", "The presenter failed."));
    }

    sealed class PresenterWhoseRequestPublishes(IIntegrationEventPublisher events)
        : Presenter(null!), IIntegrationEventHandler<Counted> {
        public async Task<Result<Unit>> HandleAsync(IEnvelope<Counted> envelope) {
            await events.PublishAsync(new Other(), CancellationToken.None);
            return Unit.Value;
        }
    }

    sealed class OtherPresenter() : Presenter(null!), IIntegrationEventHandler<Other> {
        public int Seen { get; private set; }

        public Task<Result<Unit>> HandleAsync(IEnvelope<Other> envelope) {
            Seen++;
            return Done;
        }
    }

    sealed class Meeting {
        readonly TaskCompletionSource bothArrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int arrived;

        public TaskCompletionSource FirstArrived { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task ArriveAsync() {
            if (Interlocked.Increment(ref arrived) == 2) {
                bothArrived.SetResult();
            }
            FirstArrived.TrySetResult();
            return bothArrived.Task;
        }
    }

    sealed class KnockPresenter(Meeting meeting, IIntegrationEventPublisher events)
        : Presenter(null!), IIntegrationEventHandler<Knock> {
        public int Id { get; set; }

        public async Task<Result<Unit>> HandleAsync(IEnvelope<Knock> envelope) {
            if (envelope.Message.Scope != Id) {
                return Unit.Value;
            }
            await meeting.ArriveAsync();
            await events.PublishAsync(new Other(), CancellationToken.None);
            return Unit.Value;
        }
    }

    sealed class Turns {
        int running;

        public int MostAtOnce { get; private set; }

        public void Enter() => MostAtOnce = Math.Max(MostAtOnce, Interlocked.Increment(ref running));

        public void Leave() => Interlocked.Decrement(ref running);
    }

    sealed class SpawnPresenter(IIntegrationEventPublisher events) : Presenter(null!), IIntegrationEventHandler<Counted> {
        public TaskCompletionSource Go { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task? Spawned { get; private set; }

        public Task<Result<Unit>> HandleAsync(IEnvelope<Counted> envelope) {
            Spawned = Task.Run(async () => {
                await Go.Task;
                await events.PublishAsync(new Other(), CancellationToken.None);
            });
            return Done;
        }
    }

    sealed class SlowOtherPresenter(Turns turns) : Presenter(null!), IIntegrationEventHandler<Slow> {
        readonly SemaphoreSlim gate = new(0);

        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Release() => gate.Release();

        public async Task<Result<Unit>> HandleAsync(IEnvelope<Slow> envelope) {
            turns.Enter();
            Started.TrySetResult();
            await gate.WaitAsync();
            turns.Leave();
            return Unit.Value;
        }
    }

    sealed class TurnPresenter(Turns turns) : Presenter(null!), IIntegrationEventHandler<Other> {
        public int Seen { get; private set; }

        public Task<Result<Unit>> HandleAsync(IEnvelope<Other> envelope) {
            turns.Enter();
            Seen++;
            turns.Leave();
            return Done;
        }
    }

    sealed class EndingPresenter() : Presenter(null!), IIntegrationEventHandler<Counted> {
        readonly SemaphoreSlim gate = new(0);

        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Release() => gate.Release();

        public async Task<Result<Unit>> HandleAsync(IEnvelope<Counted> envelope) {
            Started.TrySetResult();
            await gate.WaitAsync();
            envelope.Services.GetRequiredService<CountPresenter>();
            return Unit.Value;
        }
    }

    sealed class CancelledPresenter() : Presenter(null!), IIntegrationEventHandler<Counted> {
        public Task<Result<Unit>> HandleAsync(IEnvelope<Counted> envelope) {
            envelope.Cancellation.ThrowIfCancellationRequested();
            return Done;
        }
    }

    sealed class ErrorLog : ILogger<SessionRunner> {
        public int Count { get; private set; }
        public List<Exception> Exceptions { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) {
            if (logLevel >= LogLevel.Error) {
                Count++;
                if (exception is not null) {
                    Exceptions.Add(exception);
                }
            }
        }
    }
}
