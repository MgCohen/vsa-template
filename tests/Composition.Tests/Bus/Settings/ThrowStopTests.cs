namespace Composition.Tests.Bus.Settings;

using Composition.Tests.Bus.Scoped;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class ThrowStopTests {
    [Test]
    public async Task A_responder_throw_in_a_pipeline_that_stops_its_local_run_gives_the_fault_error() {
        using var services = Services(s => s.AddPipeline(new PipelineBuilder(typeof(ICommand<>)).StopOnThrow(ThrowStop.LocalRun)));

        var result = await Bus(services).Publish(new Clang());

        Assert.That(result.Error?.Code, Is.EqualTo("Fault"));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "responder" }));
    }

    [Test]
    public async Task A_typed_after_hook_gets_the_fault_of_a_responder_throw_in_a_pipeline_that_stops_its_local_run() {
        using var services = Services(s => s.AddPipeline(new PipelineBuilder(typeof(ICommand<>)).StopOnThrow(ThrowStop.LocalRun)));

        var result = await Bus(services).Publish(new Peal());

        Assert.That(result.Error?.Code, Is.EqualTo("Fault"));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "responder", "typed:Fault" }));
    }

    [Test]
    public async Task A_pipeline_that_stops_only_the_handler_overrides_a_bus_that_stops_the_publish() {
        using var services = Services(s => s.StopOnThrow(ThrowStop.Publish).AddPipeline(new PipelineBuilder<Gong>().StopOnThrow(ThrowStop.Handler)));

        var result = await Bus(services).Publish(new Gong());

        Assert.That(result.Error?.Code, Is.EqualTo("Fault"));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "throw", "ok" }));
    }

    [TestCase("validator")]
    [TestCase("hook")]
    public void A_throw_of_a_validator_or_a_before_hook_goes_to_the_caller_also_when_the_pipeline_stops_its_local_run(string throws) {
        using var services = Services(s => s
            .AddPipeline(new PipelineBuilder<Rattle>().StopOnThrow(ThrowStop.LocalRun))
            .AddPipeline(new PipelineBuilder<IRattle>()));

        var error = Assert.ThrowsAsync<InvalidOperationException>(() => Bus(services).Publish(new Rattle(throws)));

        Assert.That(error!.Message, Is.EqualTo(throws));
        Assert.That(LinesOf(services), Is.Empty);
    }

    [Test]
    public void A_pipeline_that_build_makes_uses_the_throw_setting_of_the_bus() {
        using var services = Services(s => s.StopOnThrow(ThrowStop.Publish));
        var pipeline = new PipelineBuilder<Gong>().Build(services);

        var error = Assert.ThrowsAsync<InvalidOperationException>(() => pipeline.SendAsync(new Gong()));

        Assert.That(error!.Message, Is.EqualTo("gong"));
        Assert.That(LinesOf(services), Is.EqualTo(new[] { "throw" }));
    }

    [Test]
    public async Task A_run_of_one_pipeline_runs_its_each_pipeline_hooks_before_its_each_publish_hooks() {
        using var services = Services(_ => { });
        var pipeline = new PipelineBuilder<IViol>().Build(services);

        await pipeline.SendAsync(new Viol());

        Assert.That(LinesOf(services), Is.EqualTo(new[] { "a", "pipe", "publish" }));
    }

    internal static ServiceProvider Services(Action<IServiceCollection> configure) {
        var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new SettingsModule())))
            .AddSingleton<ScopeLines>();
        configure(services);
        return services.BuildServiceProvider();
    }

    static IBus Bus(ServiceProvider services) => services.CreateScope().ServiceProvider.GetRequiredService<IBus>();

    static List<string> LinesOf(ServiceProvider services) => services.GetRequiredService<ScopeLines>().Lines;
}
