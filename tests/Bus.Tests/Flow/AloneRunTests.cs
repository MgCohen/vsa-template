namespace Bus.Tests.Flow.AloneRun;

using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class AloneRunTests {
    [Test]
    public async Task T6_a_pipeline_that_runs_alone_runs_its_EachPipeline_hooks_before_its_EachPublish_hooks_at_one_priority() {
        await using var bus = TestBus.Start(new AloneModule());
        var pipeline = new PipelineBuilder<IViol>().Build(bus.Services);

        var result = await pipeline.SendAsync(new Viol());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "viol", "publish:high", "pipeline", "publish" }));
    }
}

public sealed class AloneModule : Module;

public interface IViol : IMessage;

public sealed record Viol : IViol;

public sealed class HearViol(Lines lines) : Reaction<Viol> {
    public override Task<Result> HandleAsync(IEnvelope<Viol> envelope) {
        lines.Add("viol");
        return Task.FromResult(Result.Success);
    }
}

public sealed class AfterPublish(Lines lines) : AfterHook<Viol> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<Viol> envelope, IMessageResult outcome) {
        lines.Add("publish");
        return Task.CompletedTask;
    }
}

public sealed class AfterPublishHigh(Lines lines) : AfterHook<IViol> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override int Priority => 1;

    public override Task AfterAsync(IEnvelope<IViol> envelope, IMessageResult outcome) {
        lines.Add("publish:high");
        return Task.CompletedTask;
    }
}

public sealed class AfterPipeline(Lines lines) : AfterHook<IViol> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<IViol> envelope, IMessageResult outcome) {
        lines.Add("pipeline");
        return Task.CompletedTask;
    }
}
