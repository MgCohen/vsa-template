namespace Composition.Tests.Pipeline;

using Composition.Fixtures.R1;
using Composition.Fixtures.S5;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class SampleStartTests {
    [Test]
    public void R1_a_message_with_two_response_types_stops_the_start() {
        using var services = Services(new R1Module());

        var error = Assert.Throws<InvalidOperationException>(() => MessageStart.Check(services));

        Assert.That(error!.Message, Does.StartWith($"{typeof(TwoAnswers).FullName} is a message with 2 responses"));
    }

    [Test]
    public void S5_two_responders_at_the_same_distance_stop_the_start() {
        using var services = Services(new S5Module());

        var error = Assert.Throws<InvalidOperationException>(() => MessageStart.Check(services));

        Assert.That(error!.Message, Does.Contain(typeof(TiedOrder).FullName!)
            .And.Contain(nameof(LeftOrderResponder)).And.Contain(nameof(RightOrderResponder)));
    }

    static ServiceProvider Services(Module module) {
        var services = new ServiceCollection().AddSingleton(new AppTypes(new FixedModules(module)));
        services.AddPipeline(new PipelineBuilder<IMessage>());
        return services.BuildServiceProvider();
    }
}
