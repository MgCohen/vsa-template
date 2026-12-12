namespace Bus.Tests.Smoke;

using Umpire.Kernels;
using Umpire.Messages.Contracts;

public sealed class SmokeTests {
    [Test]
    public async Task M2_a_publish_of_a_message_with_no_response_returns_a_result() {
        await using var bus = TestBus.Start(new SmokeModule());

        var result = await bus.Publish(new Pinged("one"));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "PingedReaction one" }));
    }
}

public sealed class SmokeModule : Module;

public sealed record Pinged(string Text) : IMessage;

public sealed class PingedReaction(Lines lines) : Reaction<Pinged> {
    public override Task<Result> HandleAsync(IEnvelope<Pinged> envelope) {
        lines.Add($"{nameof(PingedReaction)} {envelope.Message.Text}");
        return Task.FromResult(Result.Success);
    }
}
