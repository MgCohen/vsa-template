namespace Composition.Tests.Pipeline;

using Composition.Tests.Pipeline.Gated;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class PipelineStartTests {
    [Test]
    public void The_start_check_gives_the_no_handler_finding_for_a_type_that_the_message_filter_refuses() {
        using var services = Services(new PipelineBuilder<IGated>().Where<IMessage, IOpen>().Handlers(typeof(IGatedReaction)));
        List<string> reports = [];

        services.GetRequiredService<Pipelines>().CheckStart(new MessageChecks(), (_, text) => reports.Add(text));

        Assert.That(reports, Has.Exactly(1).StartsWith($"{typeof(Shut).FullName} has no handler."));
        Assert.That(reports, Has.None.Contains(typeof(Opened).FullName!));
    }

    [Test]
    public void The_start_gives_each_tie_together_with_the_other_errors() {
        using var services = Services(
            new PipelineBuilder<ILeftGate>().Handlers(typeof(IFirstGateReaction), typeof(ISecondGateReaction)),
            new PipelineBuilder<IRightGate>().Handlers(typeof(IFirstGateReaction), typeof(ISecondGateReaction)));

        var error = Assert.Throws<InvalidOperationException>(() => MessageStart.Check(services));

        Assert.That(error!.Message, Does.Contain($"{typeof(IFirstGateReaction).FullName} matches 2 pipelines"));
        Assert.That(error.Message, Does.Contain($"{typeof(ISecondGateReaction).FullName} matches 2 pipelines"));
    }

    [Test]
    public void A_tie_names_each_pipeline_with_its_filters_and_gives_the_fix_for_a_narrower_type() {
        using var services = Services(
            new PipelineBuilder<ILeftGate>().Handlers(typeof(IFirstGateReaction)),
            new PipelineBuilder<IRightGate>().Handlers(typeof(IFirstGateReaction)).Where<IMessage>(typeof(IRightGate)));

        var error = Assert.Throws<InvalidOperationException>(() => MessageStart.Check(services));

        Assert.That(error!.Message, Is.EqualTo(
            $"{typeof(IFirstGateReaction).FullName} matches 2 pipelines: pipeline 1 of ILeftGate (no filter); "
            + "pipeline 2 of IRightGate (Where<IMessage>(IRightGate)). So it has no one pipeline for BothGates. "
            + "Add new PipelineBuilder<BothGates>(), or make all but one of these pipelines refuse it with Where or Filter."));
    }

    [Test]
    public void A_tie_of_two_pipelines_of_the_message_type_gives_only_the_filter_fix() {
        using var services = Services(
            new PipelineBuilder<BothGates>().Handlers(typeof(IFirstGateReaction)),
            new PipelineBuilder<BothGates>().Handlers(typeof(IFirstGateReaction)).Where<IValidation>(typeof(Validator<>)));

        var error = Assert.Throws<InvalidOperationException>(() => MessageStart.Check(services));

        Assert.That(error!.Message, Does.EndWith(
            "pipeline 2 of BothGates (Where<IValidation>(Validator<>)). So it has no one pipeline for BothGates. "
            + "Make all but one of these pipelines refuse it with Where or Filter."));
    }

    static ServiceProvider Services(params PipelineBuilder[] pipelines) {
        var services = new ServiceCollection().AddSingleton(new AppTypes(new FixedModules(new GatedModule())));
        foreach (var pipeline in pipelines) {
            services.AddPipeline(pipeline);
        }
        return services.BuildServiceProvider();
    }
}
