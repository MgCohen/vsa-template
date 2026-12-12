namespace Bus.Tests.Flow.Run;

using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class RunTests {
    [Test]
    public async Task Run_a_fault_that_the_runner_catches_gives_a_failed_result() {
        await using var bus = TestBus.Start(new RunModule(), new PipelineBuilder<Forge>().Runner<CatchRunner>());

        var result = await bus.Publish(new Forge());

        Assert.That(result.Error, Is.EqualTo(new Error("Fault", "The forge failed.")));
        Assert.That(result.Envelope!.State, Is.EqualTo(EnvelopeState.Faulted));
    }

    [Test]
    public async Task Run_a_throw_of_the_responder_goes_to_the_caller() {
        await using var bus = TestBus.Start(new RunModule(), new PipelineBuilder<Smelt>());

        Assert.That(() => bus.Publish(new Smelt()),
            Throws.InvalidOperationException.With.Message.EqualTo("The smelter failed."));
    }

    [Test]
    public async Task Run_a_throw_of_an_after_hook_of_each_handler_ends_the_run_and_goes_to_the_caller() {
        await using var bus = TestBus.Start(new RunModule(), new PipelineBuilder<Crack>());

        Assert.That(() => bus.Publish(new Crack()),
            Throws.InvalidOperationException.With.Message.EqualTo("The hook failed."));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first", "after" }));
    }

    [Test]
    public void Run_a_runner_that_the_services_cannot_create_stops_the_start_with_its_name_and_the_fix() {
        Assert.That(() => TestBus.Start(new RunModule(), new PipelineBuilder<Lonely>().Runner<NeedyRunner>()),
            Throws.InvalidOperationException.With.Message
                .StartsWith($"The pipeline of {nameof(Lonely)} cannot create its runner {typeof(NeedyRunner).FullName}: ")
                .And.Message.EndsWith("Register each service of the runner constructor, or give the runner a public constructor."));
    }

    [Test]
    public async Task Run_a_publish_from_another_thread_runs_on_the_context_of_its_scope() {
        using var services = Services();
        using var scope = services.CreateScope();
        using var context = new QueueContext();
        scope.ServiceProvider.GetRequiredService<ScopeContext>().Context = context;
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();

        var result = await Task.Run(() => bus.Publish(new Probe()));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(services.GetRequiredService<SeenContext>().Context, Is.SameAs(context));
    }

    [Test]
    public async Task Run_the_bus_publishes_in_a_scope_of_a_provider_that_validates_scopes() {
        using var services = Services(validateScopes: true);
        using var scope = services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Probe());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(services.GetRequiredService<Lines>().All, Is.EqualTo(new[] { "probe:scoped" }));
    }

    [Test]
    public async Task Run_a_cancelled_publish_stops_the_next_handlers() {
        await using var bus = TestBus.Start(new RunModule(), new PipelineBuilder<Halt>());
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        Assert.That(() => bus.Bus.Publish(new Halt(), cancelled.Token), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first" }));
    }

    [Test]
    public async Task Run_a_throw_of_one_reaction_goes_on_the_envelope_and_the_next_reactions_run() {
        await using var bus = TestBus.Start(new RunModule(), new PipelineBuilder<Spill>());

        var result = await bus.Publish(new Spill());

        Assert.That(bus.Lines, Is.EqualTo(new[] { "throwing", "counting" }));
        Assert.That(result.Error, Is.EqualTo(new Error("Fault", "ThrowingSpill failed: broken")));
        Assert.That(result.Envelope!.HandlerExceptions.Select(e => e.Message), Is.EqualTo(new[] { "broken" }));
    }

    static ServiceProvider Services(bool validateScopes = false) =>
        new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new RunModule())))
            .AddSingleton<Lines>()
            .AddSingleton<SeenContext>()
            .AddScoped<ScopedProbe>()
            .AddPipeline(new PipelineBuilder<Probe>())
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = validateScopes });

    sealed class QueueContext : SynchronizationContext, IDisposable {
        readonly BlockingCollection<Posted> queue = [];
        readonly Thread thread;

        public QueueContext() {
            thread = new Thread(() => {
                SetSynchronizationContext(this);
                foreach (var posted in queue.GetConsumingEnumerable()) {
                    posted.Run(posted.State);
                }
            }) { IsBackground = true };
            thread.Start();
        }

        public override void Post(SendOrPostCallback d, object? state) => queue.Add(new Posted(d, state));

        public void Dispose() {
            queue.CompleteAdding();
            thread.Join();
            queue.Dispose();
        }

        readonly record struct Posted(SendOrPostCallback Run, object? State);
    }
}

public sealed class RunModule : Module;

public sealed record Forge : IMessage<int>;

public sealed class ForgeResponder : Responder<Forge, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<Forge> envelope) =>
        throw new InvalidOperationException("The forge failed.");
}

public sealed class CatchRunner : IRunner {
    public async Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
        try {
            await run(envelope);
        } catch (InvalidOperationException) {
            return;
        }
    }
}

public sealed record Smelt : IMessage<int>;

public sealed class SmeltResponder : Responder<Smelt, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<Smelt> envelope) =>
        throw new InvalidOperationException("The smelter failed.");
}

public sealed record Crack : IMessage;

public sealed class CrackLater(Lines lines) : Reaction<Crack> {
    public override Task<Result> HandleAsync(IEnvelope<Crack> envelope) {
        lines.Add("later");
        return Task.FromResult(Result.Success);
    }
}

public sealed class CrackFirst(Lines lines) : Reaction<Crack> {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Crack> envelope) {
        lines.Add("first");
        return Task.FromResult(Result.Success);
    }
}

public sealed class CrackAfter(Lines lines) : AfterHook<Crack> {
    public override Task AfterAsync(IEnvelope<Crack> envelope, IMessageResult outcome) {
        lines.Add("after");
        throw new InvalidOperationException("The hook failed.");
    }
}

public sealed record Lonely : IMessage;

public sealed class LonelyReaction : Reaction<Lonely> {
    public override Task<Result> HandleAsync(IEnvelope<Lonely> envelope) => Task.FromResult(Result.Success);
}

public sealed class Missing;

public sealed class NeedyRunner(Missing missing) : IRunner {
    public Missing Missing => missing;

    public Task RunAsync(Envelope envelope, Func<Envelope, Task> run) => run(envelope);
}

public sealed class SeenContext {
    public SynchronizationContext? Context { get; set; }
}

public sealed class ScopedProbe {
    public string Name => "scoped";
}

public sealed record Probe : IMessage;

public sealed class ProbeReaction(Lines lines, SeenContext seen, ScopedProbe scoped) : Reaction<Probe> {
    public override Task<Result> HandleAsync(IEnvelope<Probe> envelope) {
        seen.Context = SynchronizationContext.Current;
        lines.Add($"probe:{scoped.Name}");
        return Task.FromResult(Result.Success);
    }
}

public sealed record Halt : IMessage;

public sealed class HaltLater(Lines lines) : Reaction<Halt> {
    public override Task<Result> HandleAsync(IEnvelope<Halt> envelope) {
        lines.Add("later");
        return Task.FromResult(Result.Success);
    }
}

public sealed class HaltFirst(Lines lines) : Reaction<Halt> {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Halt> envelope) {
        lines.Add("first");
        throw new OperationCanceledException();
    }
}

public sealed record Spill : IMessage;

public sealed class CountingSpill(Lines lines) : Reaction<Spill> {
    public override Task<Result> HandleAsync(IEnvelope<Spill> envelope) {
        lines.Add("counting");
        return Task.FromResult(Result.Success);
    }
}

public sealed class ThrowingSpill(Lines lines) : Reaction<Spill> {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Spill> envelope) {
        lines.Add("throwing");
        throw new InvalidOperationException("broken");
    }
}
