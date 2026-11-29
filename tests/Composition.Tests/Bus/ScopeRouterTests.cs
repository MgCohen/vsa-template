namespace Composition.Tests.Bus;

using System.Collections.Concurrent;
using Composition.Tests.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class ScopeRouterTests {
    static readonly TimeSpan wait = TimeSpan.FromSeconds(5);
    static readonly TimeSpan quiet = TimeSpan.FromMilliseconds(200);

    [Test]
    public async Task A_run_across_scopes_skips_the_origin_and_reaches_each_other_joined_scope() {
        using var services = Services(acrossScopes: true);
        using var a = Joined(services, "a");
        using var b = Joined(services, "b");
        using var c = Joined(services, "c");

        var result = await Publish(a, new Tick());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(Arrivals(services).Take(3, wait), Is.EquivalentTo(new[] { "a", "b", "c" }));
        Assert.That(Arrivals(services).Take(1, quiet), Is.Empty);
    }

    [Test]
    public async Task A_scope_that_is_not_joined_gets_nothing() {
        using var services = Services(acrossScopes: true);
        using var a = Joined(services, "a");
        using var b = Joined(services, "b");
        using var c = Named(services, "c");

        await Publish(a, new Tick());

        Assert.That(Arrivals(services).Take(2, wait), Is.EquivalentTo(new[] { "a", "b" }));
        Assert.That(Arrivals(services).Take(1, quiet), Is.Empty);
    }

    [Test]
    public async Task A_publish_of_a_scope_that_is_not_joined_reaches_the_joined_scopes() {
        using var services = Services(acrossScopes: true);
        using var origin = Named(services, "short");
        using var b = Joined(services, "b");

        await Publish(origin, new Tick());

        Assert.That(Arrivals(services).Take(2, wait), Is.EquivalentTo(new[] { "short", "b" }));
    }

    [Test]
    public async Task An_ended_scope_gets_nothing() {
        using var services = Services(acrossScopes: true);
        using var a = Joined(services, "a");
        Joined(services, "b").Dispose();

        await Publish(a, new Tick());

        Assert.That(Arrivals(services).Take(1, wait), Is.EqualTo(new[] { "a" }));
        Assert.That(Arrivals(services).Take(1, quiet), Is.Empty);
    }

    [Test]
    public async Task A_scope_that_leaves_gets_nothing() {
        using var services = Services(acrossScopes: true);
        using var a = Joined(services, "a");
        using var b = Named(services, "b");
        b.ServiceProvider.JoinRouter().Dispose();

        await Publish(a, new Tick());

        Assert.That(Arrivals(services).Take(1, wait), Is.EqualTo(new[] { "a" }));
        Assert.That(Arrivals(services).Take(1, quiet), Is.Empty);
    }

    [Test]
    public async Task A_throw_in_another_scope_does_not_change_the_result_of_the_origin() {
        using var services = Services(acrossScopes: true);
        using var a = Joined(services, "a");
        using var b = Joined(services, "throws");

        var result = await Publish(a, new Tick());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(Arrivals(services).Take(2, wait), Is.EquivalentTo(new[] { "a", "throws" }));
    }

    [Test]
    public void A_publish_does_not_wait_for_the_other_scopes() {
        using var services = Services(acrossScopes: true);
        using var a = Joined(services, "a");
        using var b = Joined(services, "blocks");
        var gate = services.GetRequiredService<Gate>();

        var publish = Publish(a, new Tick());

        Assert.That(publish.Wait(wait), Is.True);
        Assert.That(Arrivals(services).Take(2, wait), Is.EquivalentTo(new[] { "a", "blocks" }));
        gate.Release.Set();
    }

    [Test]
    public async Task The_run_in_another_scope_is_on_the_context_of_that_scope() {
        using var services = Services(acrossScopes: true);
        using var a = Joined(services, "a");
        using var b = Joined(services, "b");
        var context = new CountingContext();
        b.ServiceProvider.GetRequiredService<ScopeContext>().Context = context;

        await Publish(a, new Tick());

        Assert.That(Arrivals(services).Take(2, wait), Is.EquivalentTo(new[] { "a", "b" }));
        Assert.That(context.Posts, Is.EqualTo(1));
    }

    [Test]
    public async Task The_runs_in_a_scope_with_no_context_are_in_the_order_of_the_publishes() {
        using var services = Services(acrossScopes: true);
        using var a = Joined(services, "a");
        using var b = Joined(services, "ordered");

        await Publish(a, new Tick(1));
        await Publish(a, new Tick(2));

        Assert.That(Arrivals(services).Take(4, wait).Where(n => n.StartsWith("ordered", StringComparison.Ordinal)),
            Is.EqualTo(new[] { "ordered:1", "ordered:2" }));
    }

    [Test]
    public async Task A_pipeline_without_the_setting_runs_only_in_the_origin() {
        using var services = Services(acrossScopes: false);
        using var a = Joined(services, "a");
        using var b = Joined(services, "b");

        await Publish(a, new Tick());

        Assert.That(Arrivals(services).Take(1, wait), Is.EqualTo(new[] { "a" }));
        Assert.That(Arrivals(services).Take(1, quiet), Is.Empty);
    }

    static ServiceProvider Services(bool acrossScopes) {
        var pipeline = new PipelineBuilder<Tick>().CallsTestHandlers().Handlers(typeof(TickHandler));
        if (acrossScopes) {
            pipeline.AcrossScopes();
        }
        var services = new ServiceCollection();
        services.AddSingleton(new AppTypes(new FixedModules()));
        services.AddSingleton<Arrived>();
        services.AddSingleton<Gate>();
        services.AddScoped<ScopeName>();
        services.AddPipeline(pipeline);
        return services.BuildServiceProvider();
    }

    static IServiceScope Named(IServiceProvider services, string name) {
        var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ScopeName>().Value = name;
        return scope;
    }

    static IServiceScope Joined(IServiceProvider services, string name) {
        var scope = Named(services, name);
        scope.ServiceProvider.JoinRouter();
        return scope;
    }

    static Task<Result<Unit>> Publish(IServiceScope scope, IMessage<Unit> message) =>
        scope.ServiceProvider.GetRequiredService<IBus>().Publish(message);

    static Arrived Arrivals(IServiceProvider services) => services.GetRequiredService<Arrived>();

    public sealed record Tick(int Number = 0) : IMessage<Unit>;

    public sealed class ScopeName {
        public string Value { get; set; } = "";
    }

    public sealed class Gate {
        public ManualResetEventSlim Release { get; } = new();
    }

    public sealed class Arrived {
        readonly BlockingCollection<string> names = [];

        public void Add(string name) => names.Add(name);

        public IReadOnlyList<string> Take(int count, TimeSpan timeout) {
            var taken = new List<string>();
            var until = DateTime.UtcNow + timeout;
            while (taken.Count < count && names.TryTake(out var name, Remaining(until))) {
                taken.Add(name);
            }
            return taken;
        }

        static TimeSpan Remaining(DateTime until) {
            var left = until - DateTime.UtcNow;
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    public sealed class TickHandler(ScopeName scope, Arrived arrived, Gate gate) : ITestHandler<Tick> {
        public Task<IMessageResult> RunAsync(IEnvelope<Tick> envelope) {
            if (scope.Value == "ordered") {
                Thread.Sleep(envelope.Message.Number == 1 ? 200 : 0);
                arrived.Add($"ordered:{envelope.Message.Number}");
                return Task.FromResult<IMessageResult>((Result<Unit>)Unit.Value);
            }
            arrived.Add(scope.Value);
            if (scope.Value == "throws") {
                throw new InvalidOperationException("The handler of this scope throws.");
            }
            if (scope.Value == "blocks") {
                gate.Release.Wait(wait);
            }
            return Task.FromResult<IMessageResult>((Result<Unit>)Unit.Value);
        }
    }

    sealed class CountingContext : SynchronizationContext {
        int posts;

        public int Posts => posts;

        public override void Post(SendOrPostCallback d, object? state) {
            Interlocked.Increment(ref posts);
            ThreadPool.QueueUserWorkItem(_ => d(state));
        }
    }
}
