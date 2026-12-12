namespace Bus.Tests.Responders;

using Microsoft.Extensions.DependencyInjection;
using OpenProbes;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class OpenCloseTests {
    [Test]
    public async Task The_message_closes_an_open_responder_with_its_response_type() {
        var log = new ProbeLog();
        await using var bus = Start(log);

        var count = await bus.Publish(new CountProbe());
        var name = await bus.Publish(new NameProbe());

        Assert.That(count.IsSuccess, Is.True);
        Assert.That(name.IsSuccess, Is.True);
        Assert.That(count.Value, Is.EqualTo(0));
        Assert.That(name.Value, Is.Null);
        Assert.That(log.All, Is.EqualTo(new[] { "ProbeResponder Int32 CountProbe", "ProbeResponder String NameProbe" }));
    }

    [Test]
    public async Task The_message_closes_an_open_validator_and_an_open_hook_at_the_publish() {
        var log = new ProbeLog();
        await using var bus = Start(log);

        var result = await bus.Publish(new Examined());

        Assert.That(result.Value, Is.EqualTo("ExaminedResponder"));
        Assert.That(log.All, Is.EqualTo(new[] { "OpenCheck Examined", "OpenAfterHook Examined" }));
    }

    [Test]
    public async Task The_scan_close_and_the_publish_close_of_an_open_validator_and_hook_give_one_run() {
        var log = new ProbeLog();
        await using var bus = Start(log);

        var result = await bus.Publish(new Inspected());

        Assert.That(result.Value, Is.EqualTo("InspectedResponder"));
        Assert.That(log.All, Is.EqualTo(new[] { "OpenCheck Inspected", "OpenAfterHook Inspected" }));
    }

    static TestBus Start(ProbeLog log) =>
        TestBus.Start([new OpenProbesModule()], services => services.AddSingleton(log), new PipelineBuilder<IMessage>());
}
