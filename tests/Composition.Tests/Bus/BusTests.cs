namespace Composition.Tests.Bus;

using Composition.Tests.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class BusTests {
    [Test]
    public async Task A_message_runs_each_pipeline_of_its_types_most_specific_first_and_a_shared_base_one_time() {
        using var services = Services(A(), B(), C());

        var result = await Publish(services, new Both());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(Lines(services), Is.EqualTo(new[] { "B", "C", "A" }));
    }

    [Test]
    public async Task A_pipeline_that_ends_the_run_stops_only_its_own_branch() {
        using var services = Services(A(), B().EndsRun(), C());

        await Publish(services, new Both());

        Assert.That(Lines(services), Is.EqualTo(new[] { "B", "C", "A" }));
    }

    [Test]
    public async Task A_base_does_not_run_when_each_branch_that_reaches_it_ends() {
        using var services = Services(A(), B().EndsRun(), C().EndsRun());

        await Publish(services, new Both());

        Assert.That(Lines(services), Is.EqualTo(new[] { "B", "C" }));
    }

    [Test]
    public async Task A_rejection_stops_only_its_own_branch_and_is_the_result() {
        using var services = Services(A(), B().BeforeStep<RejectStep>(), C());

        var result = await Publish(services, new Both());

        Assert.That(result.Error?.Code, Is.EqualTo("test.rejected"));
        Assert.That(Lines(services), Is.EqualTo(new[] { "B", "reject", "C", "A" }));
    }

    [Test]
    public async Task A_handler_that_two_pipelines_take_runs_one_time() {
        using var services = Services(A(), B().Handlers(typeof(OfBoth)), C());

        await Publish(services, new Both());

        Assert.That(Lines(services).Count(l => l == "handler"), Is.EqualTo(1));
    }

    [Test]
    public async Task Two_pipelines_of_one_type_split_by_handler_base_each_run_their_own_handler() {
        using var services = Services(
            new PipelineBuilder<Tick>().CallsTestHandlers().BeforeStep<StepA>()
                .HandlersOf(typeof(ITestHandler<>)).Except(typeof(ViewOfTick)).Handlers(typeof(OfTick)),
            new PipelineBuilder<Tick>().CallsTestHandlers().BeforeStep<StepB>()
                .HandlersOf(typeof(ViewOfTick)).Handlers(typeof(ViewOfTick)));

        var result = await Publish(services, new Tick());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(Lines(services), Is.EqualTo(new[] { "A", "tick", "B", "view" }));
    }

    [Test]
    public async Task A_step_of_each_pipeline_runs_one_time_for_two_pipelines_of_one_type() {
        using var services = Services([
            new PipelineBuilder<Tick>().CallsTestHandlers()
                .HandlersOf(typeof(ITestHandler<>)).Except(typeof(ViewOfTick)).Handlers(typeof(OfTick)),
            new PipelineBuilder<Tick>().CallsTestHandlers()
                .HandlersOf(typeof(ViewOfTick)).Handlers(typeof(ViewOfTick)),
        ], s => s.AddPipelineStep<StepC>());

        await Publish(services, new Tick());

        Assert.That(Lines(services), Is.EqualTo(new[] { "C", "tick", "view" }));
    }

    [Test]
    public async Task A_rejection_in_the_first_pipeline_of_a_type_stops_the_second() {
        using var services = Services(
            new PipelineBuilder<Tick>().CallsTestHandlers().BeforeStep<RejectStep>()
                .HandlersOf(typeof(ITestHandler<>)).Except(typeof(ViewOfTick)).Handlers(typeof(OfTick)),
            new PipelineBuilder<Tick>().CallsTestHandlers()
                .HandlersOf(typeof(ViewOfTick)).Handlers(typeof(ViewOfTick)));

        var result = await Publish(services, new Tick());

        Assert.That(result.Error?.Code, Is.EqualTo("test.rejected"));
        Assert.That(Lines(services), Is.EqualTo(new[] { "reject" }));
    }

    [Test]
    public void A_second_pipeline_of_one_type_with_the_same_handler_base_fails() {
        var services = new ServiceCollection()
            .AddPipeline(new PipelineBuilder<Tick>().CallsTestHandlers().HandlersOf(typeof(ITestHandler<>)));

        var error = Assert.Throws<InvalidOperationException>(() => services
            .AddPipeline(new PipelineBuilder<Tick>().CallsTestHandlers().HandlersOf(typeof(ITestHandler<>))));

        Assert.That(error!.Message, Does.Contain("with the same handlers"));
    }

    [Test]
    public void A_handler_that_two_pipelines_of_one_type_take_stops_the_start() {
        var start = () => new TestApp(new Doubled.DoubledModule()).Build();

        Assert.That(start, Throws.InvalidOperationException.With.Message.Contains(
            "Composition.Tests.Bus.Doubled.DoubledHandler is a handler of two pipelines of DoubledEvent"));
    }

    [Test]
    public async Task The_default_pipeline_runs_a_handler_that_no_other_pipeline_takes() {
        using var services = Services(A().Handlers(typeof(OfTick)));

        var result = await Publish(services, new Tick());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(Lines(services), Is.EqualTo(new[] { "tick" }));
    }

    [Test]
    public async Task A_message_with_a_value_and_no_pipeline_with_one_handler_gives_an_error() {
        using var services = Services(A());
        using var scope = services.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();
        bus.Subscribe(new Answer<int>(42));

        var result = await bus.Publish(new Question());

        Assert.That(result.Error?.Code, Is.EqualTo("message.no_value"));
    }

    [Test]
    public async Task A_pipeline_with_one_handler_gives_the_value_of_the_handler() {
        using var services = Services(A(), new PipelineBuilder<Question>().SingleHandler().CallsTestHandlers());
        using var scope = services.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();
        bus.Subscribe(new Answer<int>(42));

        var result = await bus.Publish(new Question());

        Assert.That(result.Value, Is.EqualTo(42));
    }

    [Test]
    public async Task A_subscription_of_a_scope_gets_only_the_publishes_of_that_scope() {
        using var services = Services(A());
        using var mine = services.CreateScope();
        using var other = services.CreateScope();
        var handler = new Counter();
        mine.ServiceProvider.GetRequiredService<IBus>().Subscribe(handler);

        await Publish(mine, new Both());
        await Publish(other, new Both());

        Assert.That(handler.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task A_subscription_ends_when_it_is_disposed_and_when_its_scope_ends() {
        using var services = Services(A());
        var handler = new Counter();
        using (var scope = services.CreateScope()) {
            var bus = scope.ServiceProvider.GetRequiredService<IBus>();
            var subscription = bus.Subscribe(handler);
            await bus.Publish(new Both());
            subscription.Dispose();
            await bus.Publish(new Both());
            bus.Subscribe(handler);
            await bus.Publish(new Both());
        }

        Assert.That(handler.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task A_subscription_of_the_root_bus_gets_the_publishes_of_each_scope() {
        using var services = Services(A());
        var handler = new Counter();
        using var subscription = services.GetRequiredService<RootBus>().Subscribe(handler);

        using (var one = services.CreateScope()) {
            await Publish(one, new Both());
        }
        using (var two = services.CreateScope()) {
            await Publish(two, new Both());
        }
        subscription.Dispose();
        using (var three = services.CreateScope()) {
            await Publish(three, new Both());
        }

        Assert.That(handler.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task A_subscription_by_type_resolves_the_handler_in_the_publishing_scope() {
        using var services = Services(A(), more: s => s.AddScoped<ScopedCounter>());
        using var scope = services.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();
        bus.Subscribe<ScopedCounter>();

        await bus.Publish(new Both());
        await bus.Publish(new Both());

        Assert.That(scope.ServiceProvider.GetRequiredService<ScopedCounter>().Count, Is.EqualTo(2));
    }

    [Test]
    public void A_subscription_of_a_type_that_is_not_a_handler_fails() {
        using var services = Services(A());
        using var scope = services.CreateScope();

        Assert.Throws<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<IBus>().Subscribe(new object()));
    }

    [Test]
    public async Task A_publish_from_another_thread_runs_on_the_context_of_its_scope() {
        using var services = Services(A());
        using var scope = services.CreateScope();
        using var context = new QueueContext();
        scope.ServiceProvider.GetRequiredService<ScopeContext>().Context = context;
        var handler = new ContextProbe();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();
        bus.Subscribe(handler);

        var result = await Task.Run(() => bus.Publish(new Both()));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(handler.Seen, Is.SameAs(context));
    }

    [Test]
    public async Task The_root_bus_works_when_the_provider_validates_scopes() {
        var collection = new ServiceCollection();
        collection.AddSingleton(new AppTypes(new FixedModules()));
        collection.AddSingleton<BusLog>();
        collection.AddPipeline(A());
        using var services = collection.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        var handler = new Counter();
        using var subscription = services.GetRequiredService<RootBus>().Subscribe(handler);

        using (var scope = services.CreateScope()) {
            await Publish(scope, new Both());
        }

        Assert.That(handler.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task A_validator_that_ends_the_run_stops_the_handler() {
        var collection = new ServiceCollection();
        collection.AddSingleton(new AppTypes(new FixedModules(), typeof(BusTests).Assembly));
        collection.AddSingleton<BusLog>();
        using var services = collection.BuildServiceProvider();
        var pipeline = new PipelineBuilder<IA>().CallsTestHandlers().ValidatorsOf(typeof(EndingValidator<>))
            .Handlers(typeof(OfBoth)).Build(services);

        var result = await pipeline.SendAsync<Unit>(new Both());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(Lines(services), Is.EqualTo(new[] { "end" }));
    }

    [Test]
    public async Task A_step_that_ends_the_run_of_a_message_with_a_value_gives_an_error() {
        using var services = Services(new PipelineBuilder<Question>().SingleHandler().CallsTestHandlers().BeforeStep<EndStep>());
        using var scope = services.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();
        bus.Subscribe(new Answer<int>(42));

        var result = await bus.Publish(new Question());

        Assert.That(result.Error?.Code, Is.EqualTo("message.no_value"));
        Assert.That(result.Error?.Message, Does.Contain("Reject(error)"));
    }

    [Test]
    public async Task A_step_of_each_pipeline_also_runs_in_the_default_pipeline() {
        using var services = Services(A(), s => s.AddPipelineStep<StepEach>());
        using var scope = services.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();
        bus.Subscribe(new OfTick(services.GetRequiredService<BusLog>()));

        await bus.Publish(new Tick());

        Assert.That(Lines(services), Is.EqualTo(new[] { "each", "tick" }));
    }

    [TestCase("off", nameof(MessageCheckLevel.Off))]
    [TestCase("Info", nameof(MessageCheckLevel.Info))]
    [TestCase("WARNING", nameof(MessageCheckLevel.Warning))]
    [TestCase("error", nameof(MessageCheckLevel.Error))]
    public void A_check_level_comes_from_the_config(string text, string level) {
        var checks = MessageChecks.From(Umpire.Config.UmpireConfig.Parse($"[umpire.messages]\nno_handler = \"{text}\"\n"));

        Assert.That(checks.NoHandler.ToString(), Is.EqualTo(level));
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

    static PipelineBuilder A() => new PipelineBuilder<IA>().CallsTestHandlers().BeforeStep<StepA>();

    static PipelineBuilder B() => new PipelineBuilder<IB>().CallsTestHandlers().BeforeStep<StepB>();

    static PipelineBuilder C() => new PipelineBuilder<IC>().CallsTestHandlers().BeforeStep<StepC>();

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

    static async Task<Result<Unit>> Publish(IServiceProvider services, IMessage<Unit> message) {
        using var scope = services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IBus>().Publish(message);
    }

    static Task<Result<Unit>> Publish(IServiceScope scope, IMessage<Unit> message) =>
        scope.ServiceProvider.GetRequiredService<IBus>().Publish(message);

    static IReadOnlyList<string> Lines(IServiceProvider services) => services.GetRequiredService<BusLog>().Lines;

    public sealed class BusLog {
        public List<string> Lines { get; } = [];
    }

    public interface IA : IMessage<Unit>;

    public interface IB : IA;

    public interface IC : IA;

    public sealed record Both : IB, IC;

    public sealed record Tick : IMessage<Unit>;

    public sealed record Question : IMessage<int>;

    public sealed class StepA(BusLog log) : LogStep(log, "A");

    public sealed class StepB(BusLog log) : LogStep(log, "B");

    public sealed class StepC(BusLog log) : LogStep(log, "C");

    public abstract class LogStep(BusLog log, string name) : BeforeStep {
        public override Task<object> BeforeAsync(Envelope envelope) {
            log.Lines.Add(name);
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class StepEach(BusLog log) : LogStep(log, "each");

    public sealed class EndStep : BeforeStep {
        public override Task<object> BeforeAsync(Envelope envelope) {
            envelope.EndRun();
            return Task.FromResult(envelope.Message);
        }
    }

    public abstract class EndingValidator<T> : Validator<T> where T : class;

    public sealed class EndOfA(BusLog log) : EndingValidator<IA> {
        public override Error? Validate(IEnvelope<IA> envelope) {
            log.Lines.Add("end");
            envelope.EndRun();
            return null;
        }
    }

    public sealed class RejectStep(BusLog log) : BeforeStep {
        public override Task<object> BeforeAsync(Envelope envelope) {
            log.Lines.Add("reject");
            envelope.Reject(new Error("test.rejected", "No."));
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class OfBoth(BusLog log) : ITestHandler<IB>, ITestHandler<IC> {
        public Task<IMessageResult> RunAsync(IEnvelope<IB> envelope) => Run();

        public Task<IMessageResult> RunAsync(IEnvelope<IC> envelope) => Run();

        Task<IMessageResult> Run() {
            log.Lines.Add("handler");
            return Task.FromResult<IMessageResult>((Result<Unit>)Unit.Value);
        }
    }

    public sealed class OfTick(BusLog log) : ITestHandler<Tick> {
        public Task<IMessageResult> RunAsync(IEnvelope<Tick> envelope) {
            log.Lines.Add("tick");
            return Task.FromResult<IMessageResult>((Result<Unit>)Unit.Value);
        }
    }

    public sealed class ViewOfTick(BusLog log) : ITestHandler<Tick> {
        public Task<IMessageResult> RunAsync(IEnvelope<Tick> envelope) {
            log.Lines.Add("view");
            return Task.FromResult<IMessageResult>((Result<Unit>)Unit.Value);
        }
    }

    public sealed class Answer<T>(T value) : ITestHandler<Question> {
        public Task<IMessageResult> RunAsync(IEnvelope<Question> envelope) =>
            Task.FromResult<IMessageResult>((Result<T>)value);
    }

    public class Counter : ITestHandler<IA> {
        public int Count { get; private set; }

        public Task<IMessageResult> RunAsync(IEnvelope<IA> envelope) {
            Count++;
            return Task.FromResult<IMessageResult>((Result<Unit>)Unit.Value);
        }
    }

    public sealed class ScopedCounter : Counter;

    public sealed class ContextProbe : ITestHandler<IA> {
        public SynchronizationContext? Seen { get; private set; }

        public Task<IMessageResult> RunAsync(IEnvelope<IA> envelope) {
            Seen = SynchronizationContext.Current;
            return Task.FromResult<IMessageResult>((Result<Unit>)Unit.Value);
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
