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
    public async Task A_typed_after_hook_of_a_unit_command_skips_a_reaction_and_gets_the_responder_outcome() {
        using var services = Services(new PipelineBuilder(typeof(ICommand<>)));

        var result = await Bus(services).Publish(new Hum());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "fail", "responder", "typed:Success" }));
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
