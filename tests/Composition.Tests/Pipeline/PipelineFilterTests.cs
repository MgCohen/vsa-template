namespace Composition.Tests.Pipeline;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class PipelineFilterTests {
    [Test]
    public async Task A_where_of_IBehaviour_refuses_each_hook_that_does_not_derive_from_its_type() {
        using var open = Services(new PipelineBuilder<Hooked>());
        using var filtered = Services(new PipelineBuilder<Hooked>().Where<IBehaviour, HookedReaction>());

        await Publish(open, new Hooked());
        await Publish(filtered, new Hooked());

        Assert.That(LinesOf(open), Is.EqualTo(new[] { "before", "hooked", "after" }));
        Assert.That(LinesOf(filtered), Is.EqualTo(new[] { "hooked" }));
    }

    [Test]
    public async Task A_priority_puts_a_wider_pipeline_before_a_narrower_one_and_both_run() {
        using var services = Services(new PipelineBuilder<Wide>().SetPriority(1), new PipelineBuilder<Narrow>());

        await Publish(services, new Narrow());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "wide", "narrow" }));
    }

    [Test]
    public async Task A_type_that_the_message_filter_refuses_goes_to_the_wider_pipeline() {
        using var services = Services(new PipelineBuilder<IInner>().Where<IMessage, IFlagged>(), new PipelineBuilder<IOuter>());

        await Publish(services, new Flagged());
        await Publish(services, new Unflagged());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "inner:Flagged", "outer:Flagged", "outer:Unflagged" }));
    }

    [Test]
    public async Task A_filter_of_IMessage_routes_only_the_types_that_its_function_accepts() {
        using var services = Services(new PipelineBuilder<IOuter>().Filter<IMessage>(type => type == typeof(Flagged)));

        await Publish(services, new Flagged());
        await Publish(services, new Unflagged());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "inner:Flagged", "outer:Flagged" }));
    }

    [Test]
    public void Two_pipelines_of_one_type_with_a_filter_function_are_never_equal() {
        var services = new ServiceCollection().AddPipeline(new PipelineBuilder<Wide>().Filter<IHandler>(_ => true));

        Assert.DoesNotThrow(() => services.AddPipeline(new PipelineBuilder<Wide>().Filter<IHandler>(_ => true)));
    }

    [Test]
    public void Two_pipelines_of_one_type_with_the_same_except_are_equal() {
        var services = new ServiceCollection().AddPipeline(new PipelineBuilder<Wide>().Except(typeof(WideReaction)));

        var error = Assert.Throws<InvalidOperationException>(
            () => services.AddPipeline(new PipelineBuilder<Wide>().Except(typeof(WideReaction))));

        Assert.That(error!.Message, Does.Contain("with the same filters"));
    }

    [Test]
    public async Task A_pipeline_with_only_an_except_is_a_catch_so_a_match_wins() {
        using var services = Services(
            new PipelineBuilder<Wide>().Except(typeof(NarrowReaction)),
            new PipelineBuilder<Wide>().Where<IHandler, WideReaction>().BeforeStep<WideStep>());

        await Publish(services, new Wide());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "step", "wide" }));
    }

    [Test]
    public async Task A_listed_open_handler_is_a_match_of_its_pipeline() {
        using var services = Services(
            new PipelineBuilder<Wide>(),
            new PipelineBuilder<Wide>().Except(typeof(WideReaction)).Handlers(typeof(OpenReaction<>)).BeforeStep<WideStep>());

        await Publish(services, new Wide());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "wide", "step", "open:Wide" }));
    }

    static ServiceProvider Services(params PipelineBuilder[] pipelines) {
        var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(), typeof(PipelineFilterTests).Assembly))
            .AddSingleton<FilterLines>();
        foreach (var pipeline in pipelines) {
            services.AddPipeline(pipeline);
        }
        return services.BuildServiceProvider();
    }

    static async Task<Result> Publish(ServiceProvider services, IMessage message) {
        using var scope = services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IBus>().Publish(message);
    }

    static List<string> LinesOf(ServiceProvider services) => services.GetRequiredService<FilterLines>().Values;

    public sealed class FilterLines {
        public List<string> Values { get; } = [];
    }

    public sealed record Hooked : IMessage;

    public record Wide : IMessage;

    public sealed record Narrow : Wide;

    public interface IOuter : IMessage;

    public interface IInner : IOuter;

    public interface IFlagged;

    public sealed record Flagged : IInner, IFlagged;

    public sealed record Unflagged : IInner;

    public abstract class FilterReaction<TMessage>(FilterLines lines, string line) : IHandler<TMessage> where TMessage : class {
        public TriggerScope? Scope => TriggerScope.EachPublish;

        public int Priority => 0;

        public Task<Result> HandleAsync(IEnvelope<TMessage> envelope) {
            lines.Values.Add(line.Replace("{0}", envelope.Message.GetType().Name, StringComparison.Ordinal));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class HookedReaction(FilterLines lines) : FilterReaction<Hooked>(lines, "hooked");

    public sealed class WideReaction(FilterLines lines) : FilterReaction<Wide>(lines, "wide");

    public sealed class NarrowReaction(FilterLines lines) : FilterReaction<Narrow>(lines, "narrow");

    public sealed class OuterReaction(FilterLines lines) : FilterReaction<IOuter>(lines, "outer:{0}");

    public sealed class InnerReaction(FilterLines lines) : FilterReaction<IInner>(lines, "inner:{0}");

    public sealed class OpenReaction<TMessage>(FilterLines lines) : FilterReaction<TMessage>(lines, "open:{0}")
        where TMessage : class;

    public sealed class BeforeHooked(FilterLines lines) : BeforeHook<Hooked> {
        public override Task<Hooked> BeforeAsync(IEnvelope<Hooked> envelope) {
            lines.Values.Add("before");
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class AfterHooked(FilterLines lines) : AfterHook<Hooked> {
        public override Task AfterAsync(IEnvelope<Hooked> envelope, IMessageResult outcome) {
            lines.Values.Add("after");
            return Task.CompletedTask;
        }
    }

    public sealed class WideStep(FilterLines lines) : BeforeStep {
        public override Task<object> BeforeAsync(Envelope envelope) {
            lines.Values.Add("step");
            return Task.FromResult(envelope.Message);
        }
    }
}
