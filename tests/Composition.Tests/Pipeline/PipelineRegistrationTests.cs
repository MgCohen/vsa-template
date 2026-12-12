namespace Composition.Tests.Pipeline;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class PipelineRegistrationTests {
    [Test]
    public async Task A_handler_goes_to_the_pipeline_of_the_nearest_type() {
        using var services = Services(new PipelineBuilder<Moved>(), new PipelineBuilder<Jumped>().SingleHandler());

        await Publish(services, new Jumped());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "jumped" }));
    }

    [Test]
    public async Task A_class_pipeline_wins_over_an_interface_pipeline() {
        using var services = Services(new PipelineBuilder<IMarked>(), new PipelineBuilder<Plain>());

        await Publish(services, new Dual());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "dual" }));
    }

    [Test]
    public async Task A_match_wins_over_a_catch_and_a_refusal_sends_the_handler_to_the_catch() {
        using var services = Services(
            new PipelineBuilder<Sorted>(),
            new PipelineBuilder<Sorted>().Where<IHandler, SpecialReaction<Sorted>>());

        await Publish(services, new Sorted());

        Assert.That(LinesOf(services), Is.EquivalentTo(new[] { "special", "plain" }));
    }

    [Test]
    public void A_handler_that_two_interface_pipelines_take_stops_the_publish() {
        using var services = Services(new PipelineBuilder<ILeft>(), new PipelineBuilder<IRight>());

        var error = Assert.ThrowsAsync<InvalidOperationException>(() => Publish(services, new Split()));

        Assert.That(error!.Message, Does.StartWith(
            $"{typeof(SplitReaction).FullName} matches the pipelines of ILeft and IRight, so it has no one pipeline for Split."));
    }

    [Test]
    public async Task A_validator_that_the_filter_of_its_kind_refuses_does_not_run() {
        using var open = Services(new PipelineBuilder<Checked>());
        using var filtered = Services(new PipelineBuilder<Checked>().Filter<IValidation>(v => v != typeof(FailingCheck)));

        var refused = await Publish(open, new Checked());
        var passed = await Publish(filtered, new Checked());

        Assert.That(refused.Error?.Code, Is.EqualTo("checked.failed"));
        Assert.That(passed.IsSuccess, Is.True);
    }

    [Test]
    public async Task A_where_of_IBehaviour_refuses_each_hook_that_does_not_derive_from_its_type() {
        using var services = Services(new PipelineBuilder<Checked>().Where<IBehaviour, CheckedReaction>());

        var result = await Publish(services, new Checked());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "checked" }));
    }

    [Test]
    public async Task A_message_filter_routes_only_the_message_types_that_it_accepts() {
        using var services = Services(new PipelineBuilder<IRouted>().Where<IMessage, IReplayable>());

        await Publish(services, new Kept());
        await Publish(services, new Skipped());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "routed:Kept" }));
    }

    [Test]
    public async Task Sibling_pipelines_run_in_the_order_of_their_creation() {
        using var services = Services(new PipelineBuilder<ISecond>(), new PipelineBuilder<IFirst>());

        await Publish(services, new Paired());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "second", "first" }));
    }

    [Test]
    public async Task A_pipeline_with_a_higher_priority_runs_first() {
        using var services = Services(new PipelineBuilder<ISecond>(), new PipelineBuilder<IFirst>().SetPriority(1));

        await Publish(services, new Paired());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "first", "second" }));
    }

    [Test]
    public void A_filter_of_a_type_that_is_not_a_kind_fails() {
        var error = Assert.Throws<ArgumentException>(() => new PipelineBuilder<Sorted>().Where<string>(typeof(object)));

        Assert.That(error!.Message, Does.StartWith("System.String is not a kind of a pipeline filter."));
    }

    static ServiceProvider Services(params PipelineBuilder[] pipelines) {
        var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(), typeof(PipelineRegistrationTests).Assembly))
            .AddSingleton<Lines>();
        foreach (var pipeline in pipelines) {
            services.AddPipeline(pipeline);
        }
        return services.BuildServiceProvider();
    }

    static async Task<Result> Publish(ServiceProvider services, IMessage message) {
        using var scope = services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IBus>().Publish(message);
    }

    static List<string> LinesOf(ServiceProvider services) => services.GetRequiredService<Lines>().Values;

    public sealed class Lines {
        public List<string> Values { get; } = [];
    }

    public record Moved : IMessage;

    public sealed record Jumped : Moved;

    public interface IMarked : IMessage;

    public record Plain : IMessage;

    public sealed record Dual : Plain, IMarked;

    public sealed record Sorted : IMessage;

    public interface ILeft : IMessage;

    public interface IRight : IMessage;

    public sealed record Split : ILeft, IRight;

    public sealed record Checked : IMessage;

    public interface IRouted : IMessage;

    public interface IReplayable;

    public sealed record Kept : IRouted, IReplayable;

    public sealed record Skipped : IRouted;

    public interface IFirst : IMessage;

    public interface ISecond : IMessage;

    public sealed record Paired : IFirst, ISecond;

    public abstract class Reaction<TMessage>(Lines lines, string line) : IHandler<TMessage> where TMessage : class {
        public TriggerScope? Scope => TriggerScope.EachPublish;

        public int Priority => 0;

        public Task<Result> HandleAsync(IEnvelope<TMessage> envelope) {
            lines.Values.Add(line);
            return Task.FromResult(Result.Success);
        }
    }

    public abstract class SpecialReaction<TMessage>(Lines lines, string line) : Reaction<TMessage>(lines, line)
        where TMessage : class;

    public sealed class JumpedReaction(Lines lines) : Reaction<Jumped>(lines, "jumped");

    public sealed class DualReaction(Lines lines) : Reaction<Dual>(lines, "dual");

    public sealed class SpecialSortedReaction(Lines lines) : SpecialReaction<Sorted>(lines, "special");

    public sealed class PlainSortedReaction(Lines lines) : Reaction<Sorted>(lines, "plain");

    public sealed class SplitReaction(Lines lines) : Reaction<Split>(lines, "split");

    public sealed class CheckedReaction(Lines lines) : Reaction<Checked>(lines, "checked");

    public sealed class FailingCheck : Validator<Checked> {
        public override Error? Validate(IEnvelope<Checked> envelope) => new("checked.failed", "The check failed.");
    }

    public sealed class RoutedReaction(Lines lines) : IHandler<IRouted> {
        public TriggerScope? Scope => TriggerScope.EachPublish;

        public int Priority => 0;

        public Task<Result> HandleAsync(IEnvelope<IRouted> envelope) {
            lines.Values.Add($"routed:{envelope.Message.GetType().Name}");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class FirstReaction(Lines lines) : Reaction<IFirst>(lines, "first");

    public sealed class SecondReaction(Lines lines) : Reaction<ISecond>(lines, "second");
}
