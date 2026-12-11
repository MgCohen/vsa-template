namespace Composition.Tests.Pipeline;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;

public sealed class HandlerCallTests {
    [TestCase(typeof(string))]
    [TestCase(typeof(EventHandlerCall<Rung>))]
    [TestCase(typeof(HandlerCall<,>))]
    [TestCase(typeof(AbstractCall<>))]
    [TestCase(typeof(CallWithParameter<>))]
    public void Calls_rejects_a_type_that_is_not_a_handler_call(Type notACall) {
        var error = Assert.Throws<ArgumentException>(() => new PipelineBuilder<Rung>().Calls(notACall));

        Assert.That(error!.Message, Does.StartWith($"{notACall.FullName} is not a handler call."));
    }

    [Test]
    public void A_listed_handler_that_implements_only_the_marker_stops_the_pipeline_build() {
        var error = Assert.Throws<InvalidOperationException>(
            () => new PipelineBuilder<Ping>().Handlers(typeof(MarkerOnlyHandler<Ping>)));

        Assert.That(error!.Message, Does.StartWith($"{typeof(MarkerOnlyHandler<Ping>).FullName} implements IHandler<TMessage> only"));
        Assert.That(error.Message, Does.Contain("IHandler<TMessage, TResponse>"));
    }

    [Test]
    public void A_scanned_closed_class_that_implements_only_the_marker_stops_the_start_of_the_bus() {
        using var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(), MarkerOnlyAssembly.WithClosedHandlerOf(typeof(Ping))))
            .AddPipeline(new PipelineBuilder<Rung>())
            .BuildServiceProvider();

        var error = Assert.Throws<InvalidOperationException>(() => services.GetRequiredService<Pipelines>());

        Assert.That(error!.Message, Does.StartWith($"{MarkerOnlyAssembly.ClosedName} implements IHandler<TMessage> only"));
        Assert.That(error.Message, Does.Contain("IHandler<TMessage, TResponse>"));
    }

    [Test]
    public void An_open_auto_register_class_that_implements_only_the_marker_stops_the_close_of_the_open_classes() {
        var types = new AppTypes(new FixedModules(), MarkerOnlyAssembly.WithOpenAutoRegisteredHandler());

        var error = Assert.Throws<InvalidOperationException>(() => OpenDescriptors.Close(new ServiceCollection(), types, []));

        Assert.That(error!.Message, Does.StartWith($"{MarkerOnlyAssembly.OpenName} implements IHandler<TMessage> only"));
    }

    [Test]
    public void A_subscribe_of_a_handler_that_implements_only_the_marker_fails() {
        using var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules()))
            .AddPipeline(new PipelineBuilder<Rung>())
            .BuildServiceProvider();
        using var scope = services.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();

        var error = Assert.Throws<InvalidOperationException>(() => bus.Subscribe(new MarkerOnlyHandler<Ping>()));

        Assert.That(error!.Message, Does.StartWith($"{typeof(MarkerOnlyHandler<Ping>).FullName} implements IHandler<TMessage> only"));
    }

    [Test]
    public async Task A_pipeline_with_no_call_line_calls_an_interface_handler_and_a_test_handler() {
        using var services = Services();
        var pipeline = new PipelineBuilder<Rung>()
            .Handlers(typeof(InterfaceRungHandler), typeof(TestRungHandler))
            .Build(services);

        var result = await pipeline.SendAsync<Unit>(new Rung());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(services.GetRequiredService<InterfaceRungHandler>().Handled, Is.EqualTo(1));
        Assert.That(services.GetRequiredService<TestRungHandler>().Handled, Is.EqualTo(1));
    }

    [Test]
    public async Task CallsEventHandlers_calls_an_interface_handler_and_a_class_handler_of_an_event() {
        using var services = Services();
        var pipeline = new PipelineBuilder<Rung>()
            .CallsEventHandlers()
            .Handlers(typeof(InterfaceRungHandler), typeof(BaseRungHandler))
            .Build(services);

        var result = await pipeline.SendAsync<Unit>(new Rung());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(services.GetRequiredService<InterfaceRungHandler>().Handled, Is.EqualTo(1));
        Assert.That(services.GetRequiredService<BaseRungHandler>().Handled, Is.EqualTo(1));
    }

    [Test]
    public async Task AfterHandled_runs_after_an_error_result_and_not_after_a_throw() {
        using var services = Services();
        var pipeline = new PipelineBuilder<Rung>()
            .CallsEventHandlers()
            .Handlers(typeof(ErrorRungHandler), typeof(ThrowingRungHandler))
            .AfterHandled<WatchedRungHandler>(handler => handler.AfterHandled++)
            .Build(services);

        await pipeline.SendAsync<Unit>(new Rung());

        Assert.That(services.GetRequiredService<ErrorRungHandler>().AfterHandled, Is.EqualTo(1));
        Assert.That(services.GetRequiredService<ThrowingRungHandler>().AfterHandled, Is.EqualTo(0));
    }

    [Test]
    public async Task The_same_AfterHandled_action_two_times_runs_one_time() {
        using var services = Services();
        Action<WatchedRungHandler> count = handler => handler.AfterHandled++;
        var pipeline = new PipelineBuilder<Rung>()
            .CallsEventHandlers()
            .CallsEventHandlers()
            .Handlers(typeof(ErrorRungHandler))
            .AfterHandled(count)
            .AfterHandled(count)
            .Build(services);

        await pipeline.SendAsync<Unit>(new Rung());

        Assert.That(services.GetRequiredService<ErrorRungHandler>().AfterHandled, Is.EqualTo(1));
    }

    static ServiceProvider Services() => new ServiceCollection()
        .AddSingleton(new AppTypes(new FixedModules()))
        .AddSingleton<InterfaceRungHandler>()
        .AddSingleton<BaseRungHandler>()
        .AddSingleton<TestRungHandler>()
        .AddSingleton<ErrorRungHandler>()
        .AddSingleton<ThrowingRungHandler>()
        .BuildServiceProvider();

    public sealed record Ping;

    public sealed record Rung : IntegrationEvent;

    public sealed class MarkerOnlyHandler<TMessage> : IHandler<TMessage> where TMessage : class;

    public sealed class InterfaceRungHandler : IIntegrationEventHandler<Rung> {
        public int Handled { get; private set; }

        public Task<Result<Unit>> HandleAsync(IEnvelope<Rung> envelope) {
            Handled++;
            return Task.FromResult<Result<Unit>>(Unit.Value);
        }
    }

    public sealed class BaseRungHandler : IntegrationEventHandler<Rung> {
        public int Handled { get; private set; }

        public override Task<Result<Unit>> HandleAsync(IEnvelope<Rung> envelope) {
            Handled++;
            return Done;
        }
    }

    public sealed class TestRungHandler : ITestHandler<Rung, Unit> {
        public int Handled { get; private set; }

        public Task<Result<Unit>> HandleAsync(IEnvelope<Rung> envelope) {
            Handled++;
            return Task.FromResult<Result<Unit>>(Unit.Value);
        }
    }

    public abstract class WatchedRungHandler : IntegrationEventHandler<Rung> {
        public int AfterHandled { get; set; }
    }

    public sealed class ErrorRungHandler : WatchedRungHandler {
        public override Task<Result<Unit>> HandleAsync(IEnvelope<Rung> envelope) =>
            Task.FromResult<Result<Unit>>(new Error("rung.error", "The handler failed."));
    }

    public sealed class ThrowingRungHandler : WatchedRungHandler {
        public override Task<Result<Unit>> HandleAsync(IEnvelope<Rung> envelope) =>
            throw new InvalidOperationException("broken");
    }

    public abstract class AbstractCall<TMessage> : HandlerCall<IHandler<TMessage>, TMessage>
        where TMessage : class;

    public sealed class CallWithParameter<TMessage>(string name) : HandlerCall<IHandler<TMessage>, TMessage>
        where TMessage : class {
        public string Name { get; } = name;

        public override Task<IMessageResult> CallAsync(
            IHandler<TMessage> handler, IEnvelope<TMessage> envelope) =>
            Task.FromResult<IMessageResult>((Result<Unit>)Unit.Value);
    }
}
