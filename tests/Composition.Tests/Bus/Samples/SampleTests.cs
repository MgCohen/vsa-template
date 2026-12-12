namespace Composition.Tests.Bus.Samples;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class SampleTests {
    [Test]
    public async Task S1_and_S6_a_command_runs_its_validator_and_responder_and_the_inner_publish_runs_inside_the_handler() {
        using var services = Services(new PipelineBuilder(typeof(ICommand<>)), new PipelineBuilder<IGoldChange>());

        var result = await Bus(services).Publish(new BuyPack(3));

        Assert.That(result.Value, Is.EqualTo(new Receipt(3)));
        Assert.That(LinesOf(services), Is.EqualTo(new[] {
            "validate", "buy", "wallet:-30", "audit", "stats", "audit", "summary", "record:GoldChanged",
            "after:Success", "record:BuyPack" }));
    }

    [Test]
    public async Task S2_an_event_runs_its_reactions_with_a_hook_of_each_handler_a_hook_of_the_pipeline_and_a_hook_of_the_publish() {
        using var services = Services(new PipelineBuilder<IGoldChange>());

        var result = await Bus(services).Publish(new GoldChanged(5));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "wallet:5", "audit", "stats", "audit", "summary", "record:GoldChanged" }));
    }

    [Test]
    public async Task S3_the_nearest_responder_and_the_base_reaction_run_and_the_reaction_of_the_default_pipeline_does_not() {
        using var services = Services(new PipelineBuilder(typeof(ICommand<>)));

        var result = await Bus(services).Publish(new FireballHit(9));

        Assert.That(result.Value, Is.EqualTo(new DamageResult(18)));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "fireball", "log", "summary", "record:FireballHit" }));
    }

    [Test]
    public async Task S4_a_validator_reject_ends_the_publish_and_the_after_hook_still_runs() {
        using var services = Services(new PipelineBuilder(typeof(ICommand<>)), new PipelineBuilder<IGoldChange>());

        var result = await Bus(services).Publish(new BuyPack(0));

        Assert.That(result.Error?.Code, Is.EqualTo("pack.count"));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "validate", "after:pack.count", "record:BuyPack" }));
    }

    [Test]
    public async Task A_responder_only_in_the_default_pipeline_runs_also_when_a_reaction_pipeline_is_reached() {
        using var services = Services(new PipelineBuilder<IMarked>().Where<IHandler, MarkedReaction>());

        var result = await Bus(services).Publish(new MarkedCommand());

        Assert.That(result.Value, Is.EqualTo(7));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "marked", "responder", "record:MarkedCommand" }));
    }

    [Test]
    public async Task A_validator_reject_in_a_narrower_reaction_pipeline_ends_the_publish_before_the_responder() {
        using var services = Services(
            new PipelineBuilder(typeof(ICommand<>)),
            new PipelineBuilder<Locked>().Where<IHandler, LockedSeen>());

        var result = await Bus(services).Publish(new Locked(true));

        Assert.That(result.Error?.Code, Is.EqualTo("locked.rejected"));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "validate", "record:Locked" }));
    }

    [Test]
    public async Task A_later_pipeline_gets_no_handler_exception_of_an_earlier_pipeline_and_the_caller_gets_all() {
        using var services = Services(
            new PipelineBuilder<Spill>().Where<IHandler, SpillThrows>(),
            new PipelineBuilder<ISpill>().Where<IHandler, SpillSeen>().AfterStep<SpillCount>());

        var result = await Bus(services).Publish(new Spill());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "seen", "exceptions:0:True", "record:Spill" }));
        Assert.That(result.Envelope!.HandlerExceptions.Select(e => e.Message), Is.EqualTo(new[] { "spill" }));
    }

    [Test]
    public async Task An_end_of_the_run_before_the_responder_of_a_unit_command_gives_a_unit_success() {
        using var services = Services(
            new PipelineBuilder(typeof(ICommand<>)),
            new PipelineBuilder<Paused>().Where<IHandler, PausedSeen>().BeforeStep<PauseStep>());

        var result = await Bus(services).Publish(new Paused());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "record:Paused" }));
    }

    static ServiceProvider Services(params PipelineBuilder[] pipelines) {
        var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new SamplesModule())))
            .AddSingleton<SampleLines>();
        foreach (var pipeline in pipelines) {
            services.AddPipeline(pipeline);
        }
        return services.BuildServiceProvider();
    }

    static IBus Bus(ServiceProvider services) => services.CreateScope().ServiceProvider.GetRequiredService<IBus>();

    static List<string> LinesOf(ServiceProvider services) => services.GetRequiredService<SampleLines>().Lines;
}
