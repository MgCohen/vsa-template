namespace Composition.Tests.Bus;

using Composition.Tests.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class PublishFlowTests {
    [Test]
    public async Task A_reaction_only_in_the_default_pipeline_does_not_run_when_the_message_reaches_another_pipeline() {
        using var services = Services(new PipelineBuilder<IFlow>().Handlers(typeof(FlowReaction), typeof(SideReaction)));

        await Publish(services, new Flowed());
        await Publish(services, new SideOnly());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "flow", "side" }));
    }

    [Test]
    public async Task An_event_with_no_handler_gives_the_no_handler_error() {
        using var services = Services(new PipelineBuilder<IFlow>());

        var result = await Publish(services, new Flowed());

        Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
        Assert.That(result.Envelope?.Message, Is.EqualTo(new Flowed()));
    }

    [Test]
    public async Task Each_pipeline_of_a_publish_gets_the_envelope_of_the_entry() {
        using var services = Services(
            new PipelineBuilder<IFlow>().Handlers(typeof(FlowReaction)),
            new PipelineBuilder<Flowed>().Handlers(typeof(EnvelopeProbe)));

        var result = await Publish(services, new Flowed());

        var probe = services.GetRequiredService<FlowLines>();
        Assert.That(probe.Envelopes, Has.Count.EqualTo(2));
        Assert.That(probe.Envelopes.Distinct().Single(), Is.EqualTo(result.Envelope!.Id));
    }

    [Test]
    public async Task The_responder_and_the_reactions_of_a_command_run_and_the_responder_gives_the_value() {
        using var services = Services(
            new PipelineBuilder(typeof(ICommand<>)).Handlers(typeof(CountResponder), typeof(CountSeen)),
            new PipelineBuilder<IFlow>().Handlers(typeof(FlowReaction)));
        using var scope = services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new CountFlow());

        Assert.That(result.Value, Is.EqualTo(3));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "count", "seen", "flow" }));
    }

    [Test]
    public void A_publish_of_a_type_with_two_nearest_responders_throws() {
        using var services = Services(new PipelineBuilder(typeof(ICommand<>)).Handlers(typeof(CountResponder), typeof(OtherCountResponder)));
        using var scope = services.CreateScope();

        var error = Assert.ThrowsAsync<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<IBus>().Publish(new CountFlow()));

        Assert.That(error!.Message, Does.StartWith($"{typeof(CountFlow).FullName} has two nearest responders:"));
    }

    [Test]
    public async Task A_handler_of_a_marker_interface_runs_for_each_message_that_implements_the_marker() {
        using var services = Services(
            new PipelineBuilder(typeof(ICommand<>)).Handlers(typeof(BuyPackResponder), typeof(CountResponder)),
            new PipelineBuilder<IGoldChange>().Handlers(typeof(GoldAudit)));
        using var scope = services.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();

        var bought = await bus.Publish(new BuyPack(5));
        var counted = await bus.Publish(new CountFlow());

        Assert.That(bought.Value, Is.EqualTo(5));
        Assert.That(counted.Value, Is.EqualTo(3));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "buy:5", "gold:BuyPack", "count" }));
    }

    static ServiceProvider Services(params PipelineBuilder[] pipelines) {
        var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules()))
            .AddSingleton<FlowLines>();
        foreach (var pipeline in pipelines) {
            services.AddPipeline(pipeline);
        }
        return services.BuildServiceProvider();
    }

    static async Task<Result> Publish(ServiceProvider services, IMessage message) {
        using var scope = services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IBus>().Publish(message);
    }

    static List<string> LinesOf(ServiceProvider services) => services.GetRequiredService<FlowLines>().Lines;

    public sealed class FlowLines {
        public List<string> Lines { get; } = [];

        public List<long> Envelopes { get; } = [];
    }

    public interface IFlow : IMessage;

    public interface ISide : IMessage;

    public sealed record Flowed : IFlow, ISide;

    public sealed record SideOnly : ISide;

    public sealed record CountFlow : ICommand<int>, IFlow;

    public sealed class FlowReaction(FlowLines lines) : ITestReaction<IFlow> {
        public Task<Result> HandleAsync(IEnvelope<IFlow> envelope) {
            lines.Lines.Add("flow");
            lines.Envelopes.Add(envelope.Id);
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class SideReaction(FlowLines lines) : ITestReaction<ISide> {
        public Task<Result> HandleAsync(IEnvelope<ISide> envelope) {
            lines.Lines.Add("side");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class EnvelopeProbe(FlowLines lines) : ITestReaction<Flowed> {
        public Task<Result> HandleAsync(IEnvelope<Flowed> envelope) {
            lines.Envelopes.Add(envelope.Id);
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class CountResponder(FlowLines lines) : ITestHandler<CountFlow, int> {
        public Task<Result<int>> HandleAsync(IEnvelope<CountFlow> envelope) {
            lines.Lines.Add("count");
            return Task.FromResult<Result<int>>(3);
        }
    }

    public abstract class OtherCountResponder : ITestHandler<CountFlow, int> {
        public abstract Task<Result<int>> HandleAsync(IEnvelope<CountFlow> envelope);
    }

    public interface IGoldChange : IMessage;

    public sealed record BuyPack(int Cost) : ICommand<int>, IGoldChange;

    public sealed class BuyPackResponder(FlowLines lines) : ITestHandler<BuyPack, int> {
        public Task<Result<int>> HandleAsync(IEnvelope<BuyPack> envelope) {
            lines.Lines.Add($"buy:{envelope.Message.Cost}");
            return Task.FromResult<Result<int>>(envelope.Message.Cost);
        }
    }

    public sealed class GoldAudit(FlowLines lines) : ITestReaction<IGoldChange> {
        public Task<Result> HandleAsync(IEnvelope<IGoldChange> envelope) {
            lines.Lines.Add($"gold:{envelope.Message.GetType().Name}");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class CountSeen(FlowLines lines) : ITestReaction<CountFlow> {
        public Task<Result> HandleAsync(IEnvelope<CountFlow> envelope) {
            lines.Lines.Add("seen");
            return Task.FromResult(Result.Success);
        }
    }
}
