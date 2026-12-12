namespace Composition.Tests.Pipeline;

using Composition.Tests.Pipeline.OnlyReactions;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class ReactionRuleTests {
    [Test]
    public async Task A_message_with_an_int_response_and_only_a_reaction_gives_the_no_handler_error() {
        using var services = Services(new PipelineBuilder<Count>().SingleHandler().Handlers(typeof(CountReaction)));
        using var scope = services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Count());

        Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
        Assert.That(services.GetRequiredService<Reactions>().Lines, Is.Empty);
    }

    [Test]
    public async Task A_message_with_a_unit_response_and_only_a_reaction_gives_the_no_handler_error() {
        using var services = Services(new PipelineBuilder<Tap>().SingleHandler().Handlers(typeof(TapReaction)));
        var pipeline = new PipelineBuilder<Tap>().SingleHandler().Handlers(typeof(TapReaction)).Build(services);

        var result = await pipeline.SendAsync<Unit>(new Tap());

        Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
        Assert.That(services.GetRequiredService<Reactions>().Lines, Is.Empty);
    }

    [Test]
    public void An_open_generic_message_with_no_response_has_a_pipeline() {
        Assert.DoesNotThrow(() => new ServiceCollection().AddPipeline(new PipelineBuilder(typeof(Opened<>))));
    }

    [Test]
    public async Task A_pipeline_of_IMessage_is_wider_than_a_pipeline_of_an_open_command() {
        using var services = Services(
            new PipelineBuilder(typeof(IMessage)),
            new PipelineBuilder(typeof(ICommand<>)).SingleHandler().Handlers(typeof(AddHandler)));
        using var scope = services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Add());

        Assert.That(result.Value, Is.EqualTo(1));
        Assert.That(services.GetRequiredService<Reactions>().Lines, Is.EqualTo(new[] { "add" }));
    }

    [Test]
    public async Task A_run_that_a_step_ends_gives_a_result_with_no_value_for_a_message_with_no_response() {
        using var services = Services();
        var pipeline = new PipelineBuilder<Rang>()
            .Handlers(typeof(RangReaction))
            .BeforeStep<EndRunStep>()
            .AfterStep<ResultProbe>()
            .Build(services);

        await pipeline.SendAsync(new Rang());

        Assert.That(services.GetRequiredService<Reactions>().Lines, Is.EqualTo(new[] { "result:Result" }));
    }

    [Test]
    public async Task A_failed_reaction_next_to_the_responder_does_not_change_the_response() {
        using var services = Services();
        var pipeline = new PipelineBuilder<Tap>()
            .Handlers(typeof(FailedTapReaction), typeof(TapResponder))
            .AfterStep<ResultProbe>()
            .Build(services);

        var result = await pipeline.SendAsync<Unit>(new Tap());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(services.GetRequiredService<Reactions>().Lines, Is.EqualTo(new[] { "result:Result`1" }));
    }

    [Test]
    public void A_handler_that_is_a_reaction_and_a_responder_of_one_message_stops_the_pipeline_build() {
        var error = Assert.Throws<InvalidOperationException>(
            () => new PipelineBuilder<Count>().Handlers(typeof(IReactsAndResponds)));

        Assert.That(error!.Message, Does.StartWith($"{typeof(IReactsAndResponds).FullName} is a reaction and a responder of Count."));
    }

    [Test]
    public void A_reaction_to_a_type_that_is_not_a_message_is_a_handler_of_the_pipeline() {
        Assert.DoesNotThrow(() => new PipelineBuilder<Rang>().Handlers(typeof(IReactsToText)));
    }

    [Test]
    public void A_message_with_an_int_response_and_only_a_reaction_gives_the_no_handler_finding_at_the_start() {
        using var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new OnlyReactionsModule())))
            .AddSingleton(new MessageChecks { NoHandler = MessageCheckLevel.Error })
            .AddPipeline(new PipelineBuilder<Counted>().Handlers(typeof(ICountedReaction)))
            .BuildServiceProvider();

        var error = Assert.Throws<InvalidOperationException>(() => MessageStart.Check(services));

        Assert.That(error!.Message, Does.StartWith(
            $"{typeof(Counted).FullName} returns Int32, and it has no responder, so its reactions do not run."));
    }

    [Test]
    public async Task A_command_published_as_a_message_gives_a_result_with_its_envelope() {
        using var services = Services(new PipelineBuilder(typeof(ICommand<>)).SingleHandler().Handlers(typeof(AddHandler)));
        using var scope = services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish((IMessage)new Add());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Envelope?.Message, Is.EqualTo(new Add()));
    }

    [Test]
    public async Task A_failed_command_published_as_a_message_gives_the_error_with_its_envelope() {
        using var services = Services(new PipelineBuilder<Count>().SingleHandler().Handlers(typeof(CountReaction)));
        using var scope = services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish((IMessage)new Count());

        Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
        Assert.That(result.Envelope?.Message, Is.EqualTo(new Count()));
    }

    [Test]
    public async Task A_reaction_through_a_derived_interface_runs() {
        using var services = Services();
        var pipeline = new PipelineBuilder<Rang>().Handlers(typeof(DerivedRangReaction)).Build(services);

        var result = await pipeline.SendAsync(new Rang());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(services.GetRequiredService<Reactions>().Lines, Is.EqualTo(new[] { "derived:Rang" }));
    }

    static ServiceProvider Services(params PipelineBuilder[] pipelines) {
        var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules()))
            .AddSingleton<Reactions>();
        foreach (var pipeline in pipelines) {
            services.AddPipeline(pipeline);
        }
        return services.BuildServiceProvider();
    }

    public sealed record Count : ICommand<int>;

    public sealed record Tap : IMessage<Unit>;

    public sealed record Rang : IMessage;

    public sealed record Add : ICommand<int>;

    public sealed record Opened<T> : IMessage;

    public sealed class Reactions {
        public List<string> Lines { get; } = [];
    }

    public interface IReactsAndResponds : IHandler<Count>, IHandler<Count, int>;

    public interface IReactsToText : IHandler<string>;

    public interface ITestReaction<in TMessage> : IHandler<TMessage> where TMessage : class {
        TriggerScope? IBehaviour.Scope => TriggerScope.EachPublish;

        int IBehaviour.Priority => 0;
    }

    public abstract class Reaction<TMessage>(Reactions reactions, string line) : IHandler<TMessage> where TMessage : class {
        public TriggerScope? Scope => TriggerScope.EachPublish;

        public int Priority => 0;

        public Task<Result> HandleAsync(IEnvelope<TMessage> envelope) {
            reactions.Lines.Add(line);
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class CountReaction(Reactions reactions) : Reaction<Count>(reactions, "count");

    public sealed class TapReaction(Reactions reactions) : Reaction<Tap>(reactions, "tap");

    public sealed class RangReaction(Reactions reactions) : Reaction<Rang>(reactions, "rang");

    public sealed class FailedTapReaction : IHandler<Tap> {
        public TriggerScope? Scope => TriggerScope.EachPublish;

        public int Priority => 0;

        public Task<Result> HandleAsync(IEnvelope<Tap> envelope) =>
            Task.FromResult<Result>(new Error("tap.failed", "The tap failed."));
    }

    public sealed class TapResponder : ITestHandler<Tap, Unit> {
        public Task<Result<Unit>> HandleAsync(IEnvelope<Tap> envelope) => Task.FromResult<Result<Unit>>(Unit.Value);
    }

    public sealed class DerivedRangReaction(Reactions reactions) : ITestReaction<Rang> {
        public Task<Result> HandleAsync(IEnvelope<Rang> envelope) {
            reactions.Lines.Add("derived:Rang");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class AddHandler(Reactions reactions) : ITestHandler<Add, int> {
        public Task<Result<int>> HandleAsync(IEnvelope<Add> envelope) {
            reactions.Lines.Add("add");
            return Task.FromResult<Result<int>>(1);
        }
    }

    public sealed class EndRunStep : BeforeStep {
        public override Task<object> BeforeAsync(Envelope envelope) {
            envelope.EndRun();
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class ResultProbe(Reactions reactions) : AfterStep {
        public override Task AfterAsync(Envelope envelope) {
            reactions.Lines.Add($"result:{envelope.Result?.GetType().Name}");
            return Task.CompletedTask;
        }
    }
}
