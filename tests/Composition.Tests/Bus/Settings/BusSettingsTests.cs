namespace Composition.Tests.Bus.Settings;

using Composition.Fixtures.Orphan;
using Composition.Tests.Bus.Scoped;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class BusSettingsTests {
    [Test]
    public async Task By_default_a_reaction_throw_is_an_error_and_the_next_reaction_runs() {
        using var services = Services(s => s.AddPipeline(new PipelineBuilder<Gong>()));

        var result = await Bus(services).Publish(new Gong());

        Assert.That(result.Error?.Code, Is.EqualTo("Fault"));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "throw", "ok" }));
    }

    [Test]
    public void By_default_a_responder_throw_goes_to_the_caller() {
        using var services = Services(s => s.AddPipeline(new PipelineBuilder(typeof(ICommand<>))));

        var error = Assert.ThrowsAsync<InvalidOperationException>(() => Bus(services).Publish(new Clang()));

        Assert.That(error!.Message, Is.EqualTo("clang"));
    }

    [Test]
    public async Task A_pipeline_that_stops_its_local_run_on_a_throw_overrides_the_bus_and_the_next_pipeline_runs() {
        using var services = Services(s => s
            .StopOnThrow(ThrowStop.Publish)
            .AddPipeline(new PipelineBuilder<Gong>().StopOnThrow(ThrowStop.LocalRun))
            .AddPipeline(new PipelineBuilder<IGong>().Where<IHandler, GongWide>()));

        var result = await Bus(services).Publish(new Gong());

        Assert.That(result.Error?.Code, Is.EqualTo("Fault"));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "throw", "wide" }));
    }

    [Test]
    public void A_bus_that_stops_the_publish_on_a_throw_gives_the_throw_to_the_caller() {
        using var services = Services(s => s.StopOnThrow(ThrowStop.Publish).AddPipeline(new PipelineBuilder<Gong>()));

        var error = Assert.ThrowsAsync<InvalidOperationException>(() => Bus(services).Publish(new Gong()));

        Assert.That(error!.Message, Is.EqualTo("gong"));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "throw" }));
    }

    [Test]
    public async Task A_pipeline_from_the_original_gets_the_message_before_the_replace_of_an_earlier_pipeline() {
        using var services = Services(s => s
            .AddPipeline(new PipelineBuilder<Note>().Where<IHandler, NoteFirst>())
            .AddPipeline(new PipelineBuilder<INote>().Where<IHandler, NoteWide>().Where<IBeforeCall, INoMark>().FromOriginal()));

        await Bus(services).Publish(new Note(1));

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "first:2", "wide:1" }));
    }

    [Test]
    public async Task A_default_pipeline_of_the_consumer_replaces_the_default_pipeline_of_the_bus() {
        using var services = Services(s => s
            .AddDefaultPipeline(new PipelineBuilder<IMessage>().BeforeStep<LoneTag>())
            .AddPipeline(new PipelineBuilder<IShelf>()));

        await Bus(services).Publish(new Lone());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "tag", "lone" }));
    }

    [Test]
    public void A_default_pipeline_of_a_type_other_than_imessage_is_refused() {
        var error = Assert.Throws<ArgumentException>(() => new ServiceCollection().AddDefaultPipeline(new PipelineBuilder<IShelf>()));

        Assert.That(error!.Message, Does.StartWith(
            $"The default pipeline takes each message, so its type is IMessage, not {typeof(IShelf).FullName}."));
    }

    [Test]
    public void Without_a_default_pipeline_an_orphan_behaviour_stops_the_start_with_each_fix() {
        using var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new OrphanModule())))
            .AddPipeline(new PipelineBuilder<IShelf>())
            .WithoutDefaultPipeline()
            .BuildServiceProvider();

        var error = Assert.Throws<InvalidOperationException>(() => MessageStart.Check(services));

        var newLine = Environment.NewLine;
        Assert.That(error!.Message, Does.Contain(
            $"{typeof(CoinAudit).FullName} is an after hook of ICoinChange, and no pipeline accepts it, "
            + $"and the bus has no default pipeline, so it never runs.{newLine}"
            + $"Do one of these:{newLine}"
            + $"- To give ICoinChange its own pipeline: add new PipelineBuilder<ICoinChange>(), and handle the message with a handler.{newLine}"
            + $"- To run it for each message that is a ICoinChange: derive it from AfterStep<ICoinChange>, "
            + $"and call services.AddPipelineStep<CoinAudit>().{newLine}"
            + "- To keep the default pipeline: remove services.WithoutDefaultPipeline()."));
        Assert.That(error.Message, Does.Contain($"{typeof(CoinCounter).FullName} is a handler of CoinSpent, and no pipeline takes it"));
    }

    static ServiceProvider Services(Action<IServiceCollection> configure) {
        var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new SettingsModule())))
            .AddSingleton<ScopeLines>();
        configure(services);
        return services.BuildServiceProvider();
    }

    static IBus Bus(ServiceProvider services) => services.CreateScope().ServiceProvider.GetRequiredService<IBus>();

    static List<string> LinesOf(ServiceProvider services) => services.GetRequiredService<ScopeLines>().Lines;
}
