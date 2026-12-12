namespace Composition.Tests.Bus.Scoped;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class ScopeOrderTests {
    [Test]
    public async Task Each_publish_hooks_of_one_priority_run_nearest_type_first_also_from_a_later_pipeline() {
        using var services = Services(
            new PipelineBuilder<Lyre>().Where<IAfterCall, IWideMark>(),
            new PipelineBuilder<ILyre>());

        await Bus(services).Publish(new Lyre());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "a", "b", "near", "wide" }));
    }

    [Test]
    public async Task Typed_after_hooks_of_a_unit_command_skip_the_reactions_and_get_the_responder_outcome_in_each_scope() {
        using var services = Services(new PipelineBuilder(typeof(ICommand<>)));

        var result = await Bus(services).Publish(new Hum());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(LinesOf(services), Is.EqualTo(new[] {
            "fail", "responder", "typed:Success", "ok", "pipe:Success", "publish:Success" }));
    }

    [Test]
    public async Task A_pipeline_run_alone_puts_an_each_publish_hook_of_a_higher_priority_before_an_each_pipeline_hook() {
        using var services = Services();
        var pipeline = new PipelineBuilder<Bow>().Build(services);

        await pipeline.SendAsync(new Bow());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "publish:5", "pipe:0", "ok" }));
    }

    [Test]
    public async Task The_validator_runs_first_and_the_hooks_of_each_stage_run_highest_priority_first_not_in_the_registration_order() {
        using var services = Services(new PipelineBuilder<Knell>());

        await Bus(services).Publish(new Knell());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "check", "before:5", "before:0", "ok", "after:5", "after:0" }));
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
