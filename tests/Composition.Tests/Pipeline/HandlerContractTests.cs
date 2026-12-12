namespace Composition.Tests.Pipeline;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;

public sealed class HandlerContractTests {
    [Test]
    public async Task A_scanned_class_that_implements_only_IHandler_of_a_message_is_a_reaction() {
        using var services = ReactionServices();
        using var scope = services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Chime());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(services.GetRequiredService<Chimes>().Count, Is.EqualTo(2));
    }

    [Test]
    public async Task The_error_of_a_reaction_is_the_error_of_the_publish() {
        using var services = ReactionServices();
        using var scope = services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Muted());

        Assert.That(result.Error?.Code, Is.EqualTo("chime.muted"));
    }

    [Test]
    public async Task An_untyped_publish_of_a_message_with_no_response_gives_a_result() {
        using var services = ReactionServices();
        using var scope = services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<Bus>().PublishObject(new Chime());

        Assert.That(result, Is.TypeOf<Result>());
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(services.GetRequiredService<Chimes>().Count, Is.EqualTo(2));
    }

    [Test]
    public void A_listed_type_with_no_handler_contract_stops_the_pipeline_build() {
        var error = Assert.Throws<InvalidOperationException>(
            () => new PipelineBuilder<Chime>().Handlers(typeof(object)));

        Assert.That(error!.Message, Does.StartWith("System.Object is not a handler."));
    }

    [Test]
    public async Task A_pipeline_with_no_call_line_calls_an_interface_handler_and_a_test_handler() {
        using var services = Services();
        var pipeline = new PipelineBuilder<Rung>()
            .Handlers(typeof(InterfaceRungHandler), typeof(TestRungHandler))
            .Build(services);

        var result = await pipeline.SendAsync(new Rung());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(services.GetRequiredService<InterfaceRungHandler>().Handled, Is.EqualTo(1));
        Assert.That(services.GetRequiredService<TestRungHandler>().Handled, Is.EqualTo(1));
    }

    [Test]
    public async Task CallsEventHandlers_calls_an_interface_handler_and_a_class_handler_of_an_event() {
        using var services = Services();
        var pipeline = new PipelineBuilder<Rung>()
            .Handlers(typeof(InterfaceRungHandler), typeof(BaseRungHandler))
            .Build(services);

        var result = await pipeline.SendAsync(new Rung());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(services.GetRequiredService<InterfaceRungHandler>().Handled, Is.EqualTo(1));
        Assert.That(services.GetRequiredService<BaseRungHandler>().Handled, Is.EqualTo(1));
    }

    [Test]
    public async Task AfterHandled_runs_after_an_error_result_and_not_after_a_throw() {
        using var services = Services();
        var pipeline = new PipelineBuilder<Rung>()
            .Handlers(typeof(ErrorRungHandler), typeof(ThrowingRungHandler))
            .AfterHandled<WatchedRungHandler>(handler => handler.AfterHandled++)
            .Build(services);

        await pipeline.SendAsync(new Rung());

        Assert.That(services.GetRequiredService<ErrorRungHandler>().AfterHandled, Is.EqualTo(1));
        Assert.That(services.GetRequiredService<ThrowingRungHandler>().AfterHandled, Is.EqualTo(0));
    }

    [Test]
    public async Task The_same_AfterHandled_action_two_times_runs_one_time() {
        using var services = Services();
        Action<WatchedRungHandler> count = handler => handler.AfterHandled++;
        var pipeline = new PipelineBuilder<Rung>()
            .Handlers(typeof(ErrorRungHandler))
            .AfterHandled(count)
            .AfterHandled(count)
            .Build(services);

        await pipeline.SendAsync(new Rung());

        Assert.That(services.GetRequiredService<ErrorRungHandler>().AfterHandled, Is.EqualTo(1));
    }

    static ServiceProvider ReactionServices() => new ServiceCollection()
        .AddSingleton(new AppTypes(new FixedModules(), typeof(HandlerContractTests).Assembly))
        .AddSingleton<Chimes>()
        .AddPipeline(new PipelineBuilder<Chime>())
        .AddPipeline(new PipelineBuilder<Muted>())
        .BuildServiceProvider();

    static ServiceProvider Services() => new ServiceCollection()
        .AddSingleton(new AppTypes(new FixedModules()))
        .AddSingleton<InterfaceRungHandler>()
        .AddSingleton<BaseRungHandler>()
        .AddSingleton<TestRungHandler>()
        .AddSingleton<ErrorRungHandler>()
        .AddSingleton<ThrowingRungHandler>()
        .BuildServiceProvider();

    public sealed record Chime : IMessage;

    public sealed record Muted : IMessage;

    public sealed class Chimes {
        public int Count { get; set; }
    }

    public sealed record Rung : IntegrationEvent;

    public sealed class FirstChimeReaction(Chimes chimes) : IHandler<Chime> {
        public TriggerScope? Scope => TriggerScope.EachPublish;

        public int Priority => 0;

        public Task<Result> HandleAsync(IEnvelope<Chime> envelope) {
            chimes.Count++;
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class MutedReaction : IHandler<Muted> {
        public TriggerScope? Scope => TriggerScope.EachPublish;

        public int Priority => 0;

        public Task<Result> HandleAsync(IEnvelope<Muted> envelope) =>
            Task.FromResult<Result>(new Error("chime.muted", "The chime is muted."));
    }

    public sealed class SecondChimeReaction(Chimes chimes) : IHandler<Chime> {
        public TriggerScope? Scope => TriggerScope.EachPublish;

        public int Priority => 0;

        public Task<Result> HandleAsync(IEnvelope<Chime> envelope) {
            chimes.Count++;
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class InterfaceRungHandler : IIntegrationEventHandler<Rung> {
        public TriggerScope? Scope => TriggerScope.EachPublish;

        public int Priority => 0;

        public int Handled { get; private set; }

        public Task<Result> HandleAsync(IEnvelope<Rung> envelope) {
            Handled++;
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class BaseRungHandler : IntegrationEventHandler<Rung> {
        public int Handled { get; private set; }

        public override Task<Result> HandleAsync(IEnvelope<Rung> envelope) {
            Handled++;
            return Done;
        }
    }

    public sealed class TestRungHandler : IHandler<Rung> {
        public TriggerScope? Scope => TriggerScope.EachPublish;

        public int Priority => 0;

        public int Handled { get; private set; }

        public Task<Result> HandleAsync(IEnvelope<Rung> envelope) {
            Handled++;
            return Task.FromResult(Result.Success);
        }
    }

    public abstract class WatchedRungHandler : IntegrationEventHandler<Rung> {
        public int AfterHandled { get; set; }
    }

    public sealed class ErrorRungHandler : WatchedRungHandler {
        public override Task<Result> HandleAsync(IEnvelope<Rung> envelope) =>
            Task.FromResult<Result>(new Error("rung.error", "The handler failed."));
    }

    public sealed class ThrowingRungHandler : WatchedRungHandler {
        public override Task<Result> HandleAsync(IEnvelope<Rung> envelope) =>
            throw new InvalidOperationException("broken");
    }
}
