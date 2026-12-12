namespace Composition.Tests.Bus;

using Composition.Tests.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class BusTests {
    [Test]
    public async Task A_message_runs_each_reached_pipeline_nearest_type_first_then_in_creation_order() {
        using var services = Services(A().Handlers(typeof(OfA)), B().Handlers(typeof(OfB)), C().Handlers(typeof(OfC)));

        var result = await Publish(services, new Both());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(Lines(services), Is.EqualTo(new[] { "b", "c", "a" }));
    }

    [Test]
    public async Task A_pipeline_with_no_handler_for_the_message_runs_nothing() {
        using var services = Services(A().Handlers(typeof(OfA)), B(), C());

        await Publish(services, new Both());

        Assert.That(Lines(services), Is.EqualTo(new[] { "a" }));
    }

    [Test]
    public async Task A_handler_that_two_pipelines_take_runs_one_time() {
        using var services = Services(A(), B().Handlers(typeof(OfBoth)), C());

        await Publish(services, new Both());

        Assert.That(Lines(services).Count(l => l == "handler"), Is.EqualTo(1));
    }

    [Test]
    public void A_second_pipeline_of_one_type_with_the_same_filter_fails() {
        var services = new ServiceCollection()
            .AddPipeline(new PipelineBuilder<Tick>().Where<IHandler>(typeof(ITestReaction<>)));

        var error = Assert.Throws<InvalidOperationException>(() => services
            .AddPipeline(new PipelineBuilder<Tick>().Where<IHandler>(typeof(ITestReaction<>))));

        Assert.That(error!.Message, Does.Contain("with the same filters"));
    }

    [Test]
    public void A_handler_that_two_pipelines_of_one_type_take_stops_the_start() {
        var start = () => new TestApp(new Doubled.DoubledModule()).Build();

        Assert.That(start, Throws.InvalidOperationException.With.Message.Contains(
            "Composition.Tests.Bus.Doubled.DoubledHandler matches 2 pipelines: ")
            .And.Message.Contains("of DoubledEvent (Where<IHandler>(ITestHandler<,>)); ")
            .And.Message.Contains("of DoubledEvent (Where<IHandler>(DoubledHandler)). So it has no one pipeline for DoubledEvent. "
                + "Make all but one of these pipelines refuse it with Where or Filter."));
    }

    [Test]
    public async Task The_default_pipeline_runs_a_handler_that_no_other_pipeline_takes() {
        using var services = Services(A().Handlers(typeof(OfTick)));

        var result = await Publish(services, new Tick());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(Lines(services), Is.EqualTo(new[] { "tick" }));
    }

    [Test]
    public async Task A_message_with_a_value_gets_it_from_its_responder_in_a_pipeline_with_many_handlers() {
        using var services = Services(A().Handlers(typeof(Answer)));
        using var scope = services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Question());

        Assert.That(result.Value, Is.EqualTo(42));
    }

    [Test]
    public async Task The_bus_publishes_in_a_scope_when_the_provider_validates_scopes() {
        var collection = new ServiceCollection();
        collection.AddSingleton(new AppTypes(new FixedModules()));
        collection.AddSingleton<BusLog>();
        collection.AddPipeline(A().Handlers(typeof(OfBoth)));
        using var services = collection.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        using (var scope = services.CreateScope()) {
            var result = await Publish(scope, new Both());

            Assert.That(result.IsSuccess, Is.True);
        }

        Assert.That(Lines(services), Is.EqualTo(new[] { "handler" }));
    }

    [Test]
    public async Task A_publish_from_another_thread_runs_on_the_context_of_its_scope() {
        using var services = Services(A().Handlers(typeof(ContextProbe)), s => s.AddSingleton<ContextProbe>());
        using var scope = services.CreateScope();
        using var context = new QueueContext();
        scope.ServiceProvider.GetRequiredService<ScopeContext>().Context = context;
        var handler = services.GetRequiredService<ContextProbe>();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();

        var result = await Task.Run(() => bus.Publish(new Both()));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(handler.Seen, Is.SameAs(context));
    }

    [TestCase("off", MessageCheckLevel.Off)]
    [TestCase("Info", MessageCheckLevel.Info)]
    [TestCase("WARNING", MessageCheckLevel.Warning)]
    [TestCase("error", MessageCheckLevel.Error)]
    public void A_check_level_comes_from_the_config(string text, MessageCheckLevel level) {
        var checks = MessageChecks.From(Umpire.Config.UmpireConfig.Parse($"[umpire.messages]\nno_handler = \"{text}\"\n"));

        Assert.That(checks.NoHandler, Is.EqualTo(level));
        Assert.That(checks.OnlyDefault, Is.EqualTo(MessageCheckLevel.Info));
    }

    [Test]
    public void A_check_level_that_is_not_known_fails() {
        Assert.Throws<InvalidOperationException>(
            () => MessageChecks.From(Umpire.Config.UmpireConfig.Parse("[umpire.messages]\nonly_default = \"loud\"\n")));
    }

    [Test]
    public void A_request_with_no_handler_stops_the_start_when_its_check_level_is_error() {
        var start = () => new TestApp(new Lonely.LonelyModule())
            .With(s => s.AddSingleton(new MessageChecks { NoHandler = MessageCheckLevel.Error }))
            .Build();

        Assert.That(start, Throws.InvalidOperationException.With.Message.Contains("Composition.Tests.Bus.Lonely.LonelyRequest has no handler"));
    }

    static PipelineBuilder A() => new PipelineBuilder<IA>();

    static PipelineBuilder B() => new PipelineBuilder<IB>();

    static PipelineBuilder C() => new PipelineBuilder<IC>();

    static ServiceProvider Services(params PipelineBuilder[] pipelines) => Services(pipelines, _ => { });

    static ServiceProvider Services(PipelineBuilder first, Action<IServiceCollection> more) => Services([first], more);

    static ServiceProvider Services(PipelineBuilder[] pipelines, Action<IServiceCollection> more) {
        var services = new ServiceCollection();
        services.AddSingleton(new AppTypes(new FixedModules()));
        services.AddSingleton<BusLog>();
        foreach (var pipeline in pipelines) {
            services.AddPipeline(pipeline);
        }
        more(services);
        return services.BuildServiceProvider();
    }

    static async Task<Result> Publish(IServiceProvider services, IMessage message) {
        using var scope = services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IBus>().Publish(message);
    }

    static Task<Result> Publish(IServiceScope scope, IMessage message) =>
        scope.ServiceProvider.GetRequiredService<IBus>().Publish(message);

    static IReadOnlyList<string> Lines(IServiceProvider services) => services.GetRequiredService<BusLog>().Lines;

    public sealed class BusLog {
        public List<string> Lines { get; } = [];
    }

    public interface IA : IMessage;

    public interface IB : IA;

    public interface IC : IA;

    public sealed record Both : IB, IC;

    public sealed record Tick : IMessage;

    public sealed record Question : ICommand<int>;

    public sealed class OfBoth(BusLog log) : IHandler<IB>, IHandler<IC> {
        public TriggerScope? Scope => TriggerScope.EachPublish;

        public int Priority => 0;

        public Task<Result> HandleAsync(IEnvelope<IB> envelope) => Run();

        public Task<Result> HandleAsync(IEnvelope<IC> envelope) => Run();

        Task<Result> Run() {
            log.Lines.Add("handler");
            return Task.FromResult(Result.Success);
        }
    }

    public abstract class LogReaction<TMessage>(BusLog log, string line) : ITestReaction<TMessage>
        where TMessage : class, IMessage {
        public Task<Result> HandleAsync(IEnvelope<TMessage> envelope) {
            log.Lines.Add(line);
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class OfA(BusLog log) : LogReaction<IA>(log, "a");

    public sealed class OfB(BusLog log) : LogReaction<IB>(log, "b");

    public sealed class OfC(BusLog log) : LogReaction<IC>(log, "c");

    public sealed class OfTick(BusLog log) : ITestReaction<Tick> {
        public Task<Result> HandleAsync(IEnvelope<Tick> envelope) {
            log.Lines.Add("tick");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class ViewOfTick(BusLog log) : ITestReaction<Tick> {
        public Task<Result> HandleAsync(IEnvelope<Tick> envelope) {
            log.Lines.Add("view");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class Answer : ITestHandler<Question, int> {
        public Task<Result<int>> HandleAsync(IEnvelope<Question> envelope) =>
            Task.FromResult<Result<int>>(42);
    }

    public sealed class ContextProbe : ITestReaction<IA> {
        public SynchronizationContext? Seen { get; private set; }

        public Task<Result> HandleAsync(IEnvelope<IA> envelope) {
            Seen = SynchronizationContext.Current;
            return Task.FromResult(Result.Success);
        }
    }

    sealed class QueueContext : SynchronizationContext, IDisposable {
        readonly System.Collections.Concurrent.BlockingCollection<Posted> queue = [];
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

        readonly record struct Posted(SendOrPostCallback Run, object? State);

        public void Dispose() {
            queue.CompleteAdding();
            thread.Join();
            queue.Dispose();
        }
    }
}
