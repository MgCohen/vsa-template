namespace Composition.Tests.Bus.Scoped;

using Composition.Tests.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class TriggerScopeTests {
    [Test]
    public async Task An_after_hook_of_an_event_with_3_reactions_runs_3_times_and_a_validator_runs_before_each_handler() {
        using var services = Services(new PipelineBuilder<Bell>().Handlers(typeof(BellA), typeof(BellB), typeof(BellC)));

        await Publish(services, new Bell());

        Assert.That(LinesOf(services), Is.EqualTo(new[] {
            "check", "a", "after", "check", "b", "after", "check", "c", "after" }));
    }

    [Test]
    public async Task The_builder_scope_runs_the_validators_and_hooks_one_time_in_the_pipeline() {
        using var services = Services(new PipelineBuilder<Bell>()
            .Scope(TriggerScope.EachPipeline)
            .Handlers(typeof(BellA), typeof(BellB), typeof(BellC)));

        await Publish(services, new Bell());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "check", "a", "b", "c", "after" }));
    }

    [Test]
    public async Task The_scope_of_a_behaviour_wins_over_the_builder_and_a_validator_runs_before_the_hook_of_its_scope() {
        using var services = Services(
            new PipelineBuilder<Gong>().Scope(TriggerScope.EachHandler).Handlers(typeof(GongA)),
            new PipelineBuilder<IGong>().Scope(TriggerScope.EachHandler).Handlers(typeof(GongB)));

        await Publish(services, new Gong());

        Assert.That(LinesOf(services), Is.EqualTo(new[] {
            "check", "enter", "a", "check", "enter", "b", "once:Success" }));
    }

    [Test]
    public async Task The_priority_of_a_behaviour_wins_over_the_type_chain_and_the_registration_order() {
        using var services = Services(new PipelineBuilder<Drum>().Handlers(typeof(DrumA), typeof(DrumB)));

        await Publish(services, new Drum());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "high", "low", "b", "high", "low", "a" }));
    }

    [Test]
    public async Task A_hook_runs_in_the_second_pipeline_of_a_type_when_the_message_filter_of_the_first_refuses_the_message() {
        using var services = Services(
            new PipelineBuilder<IWind>().Where<IMessage, IOpenWind>().Handlers(typeof(WindA)),
            new PipelineBuilder<IWind>().Handlers(typeof(WindB)));

        await Publish(services, new Flute());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "b", "wind" }));
    }

    [Test]
    public async Task A_hook_runs_in_each_pipeline_of_a_type_also_when_the_priority_puts_the_second_first() {
        using var services = Services(
            new PipelineBuilder<IHorn>().Handlers(typeof(HornA)),
            new PipelineBuilder<IHorn>().Where<IMessage, IHorn>().Handlers(typeof(HornB)).SetPriority(1));

        await Publish(services, new Horn());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "horn", "b", "horn", "a" }));
    }

    [Test]
    public async Task A_reject_before_the_second_handler_ends_the_publish_and_the_after_hooks_still_run() {
        using var services = Services(new PipelineBuilder<Bell>().Handlers(typeof(BellA), typeof(BellB), typeof(BellC)));

        var result = await Publish(services, new Bell(RejectAfter: 1));

        Assert.That(result.Error?.Code, Is.EqualTo("bell.rejected"));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "check", "a", "after", "check", "after" }));
    }

    [Test]
    public async Task The_hooks_and_the_validator_of_a_type_run_when_only_the_second_pipeline_of_the_type_is_reached() {
        using var services = Services(
            new PipelineBuilder<IChime>().Handlers(typeof(OtherChimeReaction)),
            new PipelineBuilder<IChime>().Where<IMessage, IChime>().Handlers(typeof(ChimeReaction)));

        await Publish(services, new Chime());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "check", "before", "chime", "after" }));
    }

    static ServiceProvider Services(params PipelineBuilder[] pipelines) {
        var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new ScopedModule())))
            .AddSingleton<ScopeLines>();
        foreach (var pipeline in pipelines) {
            services.AddPipeline(pipeline);
        }
        return services.BuildServiceProvider();
    }

    static async Task<Result> Publish(ServiceProvider services, IMessage message) {
        using var scope = services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IBus>().Publish(message);
    }

    static List<string> LinesOf(ServiceProvider services) => services.GetRequiredService<ScopeLines>().Lines;

    public sealed class ScopeLines {
        public List<string> Lines { get; } = [];
    }

    public abstract class LoggedReaction<TMessage>(ScopeLines lines, string line) : ITestReaction<TMessage> where TMessage : class, IMessage {
        public virtual int Priority => 0;

        public Task<Result> HandleAsync(IEnvelope<TMessage> envelope) {
            lines.Lines.Add(line);
            return Task.FromResult(Result.Success);
        }
    }

    public sealed record Bell(int RejectAfter = -1) : IMessage;

    public sealed class BellA(ScopeLines lines) : LoggedReaction<Bell>(lines, "a");

    public sealed class BellB(ScopeLines lines) : LoggedReaction<Bell>(lines, "b");

    public sealed class BellC(ScopeLines lines) : LoggedReaction<Bell>(lines, "c");

    public sealed class BellCheck(ScopeLines lines) : Validator<Bell> {
        public override Error? Validate(IEnvelope<Bell> envelope) {
            lines.Lines.Add("check");
            return lines.Lines.Count(line => line == "check") - 1 == envelope.Message.RejectAfter
                ? new Error("bell.rejected", "The bell is rejected.")
                : null;
        }
    }

    public sealed class BellAfter(ScopeLines lines) : AfterHook<Bell> {
        public override Task AfterAsync(IEnvelope<Bell> envelope, IMessageResult outcome) {
            lines.Lines.Add("after");
            return Task.CompletedTask;
        }
    }

    public interface IGong : IMessage;

    public sealed record Gong : IGong;

    public sealed class GongA(ScopeLines lines) : LoggedReaction<Gong>(lines, "a");

    public sealed class GongB(ScopeLines lines) : LoggedReaction<IGong>(lines, "b");

    public sealed class GongCheck(ScopeLines lines) : Validator<Gong> {
        public override TriggerScope? Scope => TriggerScope.EachPipeline;

        public override Error? Validate(IEnvelope<Gong> envelope) {
            lines.Lines.Add("check");
            return null;
        }
    }

    public sealed class GongEnter(ScopeLines lines) : BeforeHook<Gong> {
        public override TriggerScope? Scope => TriggerScope.EachPipeline;

        public override Task<Gong> BeforeAsync(IEnvelope<Gong> envelope) {
            lines.Lines.Add("enter");
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class GongOnce(ScopeLines lines) : AfterHook<Gong> {
        public override TriggerScope? Scope => TriggerScope.EachPublish;

        public override Task AfterAsync(IEnvelope<Gong> envelope, IMessageResult outcome) {
            lines.Lines.Add($"once:{(outcome.IsSuccess ? "Success" : outcome.Error!.Code)}");
            return Task.CompletedTask;
        }
    }

    public interface IDrum : IMessage;

    public sealed record Drum : IDrum;

    public sealed class DrumA(ScopeLines lines) : LoggedReaction<Drum>(lines, "a");

    public sealed class DrumB(ScopeLines lines) : LoggedReaction<Drum>(lines, "b") {
        public override int Priority => 3;
    }

    public sealed class DrumLow(ScopeLines lines) : BeforeHook<Drum> {
        public override Task<Drum> BeforeAsync(IEnvelope<Drum> envelope) {
            lines.Lines.Add("low");
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class DrumHigh(ScopeLines lines) : BeforeHook<IDrum> {
        public override int Priority => 5;

        public override Task<IDrum> BeforeAsync(IEnvelope<IDrum> envelope) {
            lines.Lines.Add("high");
            return Task.FromResult(envelope.Message);
        }
    }

    public interface IWind : IMessage;

    public interface IOpenWind;

    public sealed record Flute : IWind;

    public sealed class WindA(ScopeLines lines) : LoggedReaction<IWind>(lines, "a");

    public sealed class WindB(ScopeLines lines) : LoggedReaction<IWind>(lines, "b");

    public sealed class WindAfter(ScopeLines lines) : AfterHook<IWind> {
        public override Task AfterAsync(IEnvelope<IWind> envelope, IMessageResult outcome) {
            lines.Lines.Add("wind");
            return Task.CompletedTask;
        }
    }

    public interface IHorn : IMessage;

    public sealed record Horn : IHorn;

    public sealed class HornA(ScopeLines lines) : LoggedReaction<IHorn>(lines, "a");

    public sealed class HornB(ScopeLines lines) : LoggedReaction<IHorn>(lines, "b");

    public sealed class HornBefore(ScopeLines lines) : BeforeHook<IHorn> {
        public override Task<IHorn> BeforeAsync(IEnvelope<IHorn> envelope) {
            lines.Lines.Add("horn");
            return Task.FromResult(envelope.Message);
        }
    }

    public interface IChime : IMessage;

    public sealed record Chime : IChime;

    public sealed record OtherChime : IChime;

    public sealed class ChimeReaction(ScopeLines lines) : LoggedReaction<Chime>(lines, "chime");

    public sealed class OtherChimeReaction(ScopeLines lines) : LoggedReaction<OtherChime>(lines, "other");

    public sealed class ChimeCheck(ScopeLines lines) : Validator<Chime> {
        public override Error? Validate(IEnvelope<Chime> envelope) {
            lines.Lines.Add("check");
            return null;
        }
    }

    public sealed class ChimeBefore(ScopeLines lines) : BeforeHook<Chime> {
        public override Task<Chime> BeforeAsync(IEnvelope<Chime> envelope) {
            lines.Lines.Add("before");
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class ChimeAfter(ScopeLines lines) : AfterHook<Chime> {
        public override Task AfterAsync(IEnvelope<Chime> envelope, IMessageResult outcome) {
            lines.Lines.Add("after");
            return Task.CompletedTask;
        }
    }
}
