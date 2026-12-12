namespace Composition.Tests.Bus.Scoped;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class ScopeOutcomeTests {
    [Test]
    public async Task Each_publish_behaviours_run_one_time_also_when_the_first_pipeline_refuses_the_after_hook() {
        using var services = Services(
            new PipelineBuilder<Lute>().Where<IAfterCall, ILuteMark>().Handlers(typeof(LuteA)),
            new PipelineBuilder<ILute>().Handlers(typeof(LuteB)));

        await Bus(services).Publish(new Lute());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "check", "enter", "a", "b", "once:Success" }));
    }

    [Test]
    public async Task An_after_hook_gets_the_outcome_of_its_handler_of_its_pipeline_or_of_the_publish_by_its_scope() {
        using var services = Services(new PipelineBuilder<Harp>().Handlers(typeof(HarpFails), typeof(HarpOk)));

        await Bus(services).Publish(new Harp());

        Assert.That(LinesOf(services), Is.EqualTo(new[] {
            "fail", "each:harp.fail", "ok", "each:Success", "pipe:harp.fail", "publish:harp.fail" }));
    }

    [Test]
    public async Task A_typed_after_hook_of_a_command_runs_only_after_the_responder() {
        using var services = Services(new PipelineBuilder(typeof(ICommand<>))
            .Handlers(typeof(StrumFails), typeof(StrumResponder), typeof(StrumOk)));

        var result = await Bus(services).Publish(new Strum());

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(LinesOf(services), Is.EqualTo(new[] {
            "fail", "untyped:strum.fail", "ok", "untyped:Success", "responder", "typed:4", "untyped:Success" }));
    }

    [Test]
    public async Task A_typed_after_hook_does_not_run_after_an_end_of_the_run() {
        using var services = Services(new PipelineBuilder(typeof(ICommand<>)).Handlers(typeof(PluckResponder)));

        var result = await Bus(services).Publish(new Pluck());

        Assert.That(result.Error?.Code, Is.EqualTo("message.no_value"));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "end" }));
    }

    [Test]
    public async Task A_request_runs_its_validator_its_handler_and_its_typed_after_hook() {
        using var services = Services(new PipelineBuilder(typeof(IRequest<>)).Handlers(typeof(TuneHandler)));

        var result = await Bus(services).Publish(new Tune("la"));

        Assert.That(result.Value, Is.EqualTo(new TuneResponse("la")));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "check", "tune", "after:la" }));
    }

    [Test]
    public async Task An_open_generic_hook_runs_by_its_scope() {
        using var services = Services(new PipelineBuilder<IOpenTune>().Handlers(typeof(ChordA), typeof(ChordB)));

        await Bus(services).Publish(new Chord());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "a", "b", "open:Chord" }));
    }

    [Test]
    public void A_throw_of_an_each_handler_after_hook_ends_the_run_before_the_next_handler() {
        using var services = Services(new PipelineBuilder<Snap>().Handlers(typeof(SnapA), typeof(SnapB)));

        var error = Assert.ThrowsAsync<InvalidOperationException>(() => Bus(services).Publish(new Snap()));

        Assert.That(error!.Message, Is.EqualTo("snap"));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "a", "after" }));
    }

    [Test]
    public void A_validator_that_cannot_be_made_faults_the_run_and_the_after_hooks_still_run() {
        using var services = Services(new PipelineBuilder<Crack>().Handlers(typeof(CrackA)));

        Assert.ThrowsAsync<InvalidOperationException>(() => Bus(services).Publish(new Crack()));

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "after:Fault" }));
    }

    [Test]
    public async Task Handlers_of_one_priority_run_in_the_registration_order_not_in_the_name_order() {
        using var services = Services(new PipelineBuilder<Zither>());

        await Bus(services).Publish(new Zither());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "z", "a" }));
    }

    [Test]
    public async Task A_swallowed_fault_before_the_responder_of_a_unit_command_gives_a_unit_success() {
        using var services = Services(
            new PipelineBuilder<Mute>().Where<IHandler, MuteReaction>().BeforeStep<MuteFault>().Runner<SwallowRunner>(),
            new PipelineBuilder<IMuted>().Where<IHandler, MuteResponder>());

        var result = await Bus(services).Publish(new Mute());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "fault" }));
    }

    [Test]
    public async Task A_pipeline_with_ends_run_does_not_stop_a_reaction_of_a_wider_pipeline() {
        using var services = Services(
            new PipelineBuilder<Toll>().Where<IHandler, TollFirst>().EndsRun(),
            new PipelineBuilder<IToll>().Where<IHandler, TollWide>());

        await Bus(services).Publish(new Toll());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "first", "wide" }));
    }

    [Test]
    public async Task A_pipeline_with_single_handler_runs_each_of_its_reactions() {
        using var services = Services(new PipelineBuilder<Toll>().SingleHandler());

        await Bus(services).Publish(new Toll());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "first", "second" }));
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

    static IBus Bus(ServiceProvider services) => services.CreateScope().ServiceProvider.GetRequiredService<IBus>();

    static List<string> LinesOf(ServiceProvider services) => services.GetRequiredService<ScopeLines>().Lines;
}
