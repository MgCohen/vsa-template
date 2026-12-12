namespace Composition.Tests.Bus.Settings;

using Composition.Fixtures.DefaultOnly;
using Composition.Fixtures.DerivedValidator;
using Composition.Fixtures.DualHook;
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
    public void A_bus_that_stops_the_publish_on_a_throw_gives_the_throw_to_the_caller_and_the_next_pipeline_does_not_run() {
        using var services = Services(s => s
            .StopOnThrow(ThrowStop.Publish)
            .AddPipeline(new PipelineBuilder<Gong>())
            .AddPipeline(new PipelineBuilder<IGong>()));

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
            .AddDefaultPipeline(new PipelineBuilder<IMessage>().Runner<LoneTagRunner>())
            .AddPipeline(new PipelineBuilder<IShelf>()));

        await Bus(services).Publish(new Lone());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "tag", "lone" }));
    }

    [Test]
    public async Task A_message_that_only_the_default_pipeline_takes_runs_its_validator_and_its_hooks() {
        using var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new DefaultOnlyModule())))
            .AddSingleton<DefaultOnlyLog>()
            .AddBus()
            .BuildServiceProvider();

        await services.CreateScope().ServiceProvider.GetRequiredService<IBus>().Publish(new Hooked());

        Assert.That(services.GetRequiredService<DefaultOnlyLog>().Lines, Is.EqualTo(new[] {
            "HookedCheck", "HookedBeforeHook", "HookedReaction", "HookedAfterHook" }));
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
            + $"- To run it in a pipeline that refuses it: make the Where or Filter of that pipeline accept CoinAudit.{newLine}"
            + $"- To run it in a pipeline of a wider type: make it an after hook of that wider type.{newLine}"
            + "- To keep the default pipeline: remove services.WithoutDefaultPipeline()."));
        Assert.That(error.Message, Does.Contain($"{typeof(CoinCounter).FullName} is a handler of CoinSpent, and no pipeline takes it"));
        Assert.That(error.Message, Does.Contain($"{typeof(CoinCheck).FullName} is a validator of ICoinChange, and no pipeline accepts it"));
    }

    [Test]
    public void Without_a_default_pipeline_a_validator_of_a_derived_validator_base_starts() {
        using var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new DerivedValidatorModule())))
            .AddPipeline(new PipelineBuilder<IPassing>().Where<IValidation>(typeof(GateValidator<>)))
            .WithoutDefaultPipeline()
            .BuildServiceProvider();

        Assert.DoesNotThrow(() => MessageStart.Check(services));
    }

    [Test]
    public void Without_a_default_pipeline_a_hook_that_a_pipeline_refuses_as_a_before_hook_and_accepts_as_an_after_hook_starts() {
        using var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new DualHookModule())))
            .AddPipeline(new PipelineBuilder<IDual>().Where<IBeforeCall, IDualMark>())
            .WithoutDefaultPipeline()
            .BuildServiceProvider();

        Assert.DoesNotThrow(() => MessageStart.Check(services));
    }

    [Test]
    public async Task Without_a_default_pipeline_a_publish_of_a_message_with_only_orphan_handlers_names_the_missing_pipeline() {
        using var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new OrphanModule())))
            .AddPipeline(new PipelineBuilder<IShelf>())
            .WithoutDefaultPipeline()
            .BuildServiceProvider();

        var result = await services.CreateScope().ServiceProvider.GetRequiredService<IBus>().Publish(new CoinSpent());

        Assert.That(result.Error?.Message, Is.EqualTo(
            $"{typeof(CoinSpent).FullName} has the handlers CoinCounter, but no pipeline takes them, "
            + "and the bus has no default pipeline. "
            + "Add new PipelineBuilder<CoinSpent>(), or remove services.WithoutDefaultPipeline()."));
    }

    [Test]
    public async Task Without_a_default_pipeline_a_command_with_only_reactions_gives_the_no_responder_text() {
        using var services = OrphanServices(s => s);

        var result = await services.CreateScope().ServiceProvider.GetRequiredService<IBus>().Publish(new CoinTax());

        Assert.That(result.Error?.Message, Does.StartWith(
            $"{typeof(CoinTax).FullName} returns Int32, and it has no responder, so its reactions do not run."));
    }

    [Test]
    public async Task Without_a_default_pipeline_the_no_pipeline_text_names_only_the_orphan_responder() {
        using var services = OrphanServices(s => s.AddPipeline(new PipelineBuilder<CoinLoan>().Where<IHandler, CoinLoanSeen>()));

        var result = await services.CreateScope().ServiceProvider.GetRequiredService<IBus>().Publish(new CoinLoan());

        Assert.That(result.Error?.Message, Is.EqualTo(
            $"{typeof(CoinLoan).FullName} has the handlers CoinLoanResponder, but no pipeline takes them, "
            + "and the bus has no default pipeline. "
            + "Add new PipelineBuilder<CoinLoan>(), or remove services.WithoutDefaultPipeline()."));
    }

    [Test]
    public async Task A_pipeline_from_the_original_also_gets_the_original_in_another_joined_scope() {
        using var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new SettingsModule())))
            .AddSingleton<ScopeRouterTests.Arrived>()
            .AddScoped<ScopeRouterTests.ScopeName>()
            .AddPipeline(new PipelineBuilder<Echo>().AcrossScopes().FromOriginal())
            .BuildServiceProvider();
        using var a = Joined(services, "a");
        using var b = Joined(services, "b");

        await a.ServiceProvider.GetRequiredService<IBus>().Publish(new Echo(1));

        Assert.That(services.GetRequiredService<ScopeRouterTests.Arrived>().Take(2, TimeSpan.FromSeconds(5)),
            Is.EquivalentTo(new[] { "a:2", "b:2" }));
    }

    [Test]
    public async Task A_pipeline_from_the_original_also_gives_the_original_to_each_later_pipeline() {
        using var services = Services(s => s
            .AddPipeline(new PipelineBuilder<Note>().Where<IHandler, NoteFirst>())
            .AddPipeline(new PipelineBuilder<INote>().Where<IHandler, NoteWide>().Where<IBeforeCall, INoMark>().FromOriginal())
            .AddPipeline(new PipelineBuilder<INoteBase>().Where<IHandler, NoteBase>().Where<IBeforeCall, INoMark>()));

        await Bus(services).Publish(new Note(1));

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "first:2", "wide:1", "base:1" }));
    }

    static IServiceScope Joined(IServiceProvider services, string name) {
        var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ScopeRouterTests.ScopeName>().Value = name;
        scope.ServiceProvider.JoinRouter();
        return scope;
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

    static ServiceProvider OrphanServices(Func<IServiceCollection, IServiceCollection> more) =>
        more(new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new OrphanModule())))
            .AddPipeline(new PipelineBuilder<IShelf>())
            .WithoutDefaultPipeline())
            .BuildServiceProvider();
}
