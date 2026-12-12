namespace Bus.Tests.Hub;

using MessageHooks;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class MessageHookTests {
    [Test]
    public async Task M7_an_each_publish_hook_of_IMessage_records_each_publish_of_S1_one_time_with_its_outcome_across_two_pipelines() {
        var log = new MessageLog();
        await using var bus = TestBus.Start(
            [new HubModule(), new MessageHooksModule()],
            services => services.AddSingleton(log),
            new PipelineBuilder(typeof(ICommand<>)).Where<IHandler, IBuy>(),
            new PipelineBuilder<BuyCrate>().Where<IHandler, IAudit>());

        var bought = await bus.Publish(new BuyCrate(2));
        var refused = await bus.Publish(new BuyCrate(0));

        Assert.That(bought.Value, Is.EqualTo(new Crate(2)));
        Assert.That(refused.Error, Is.EqualTo(new Error("crate.count", "Buy one crate or more.")));
        Assert.That(log.All, Is.EqualTo(new[] { "record:CrateSpent:ok", "record:BuyCrate:ok", "record:BuyCrate:crate.count" }));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "audit:2", "buy:2", "spent:20" }));
    }
}

public sealed class HubModule : Module;

public sealed record Crate(int Count);

public interface IBuy;

public interface IAudit;

public sealed record BuyCrate(int Count) : ICommand<Crate>;

public sealed record CrateSpent(int Gold) : IMessage;

public sealed class CrateSpentReaction(Lines lines) : Reaction<CrateSpent> {
    public override Task<Result> HandleAsync(IEnvelope<CrateSpent> envelope) {
        lines.Add($"spent:{envelope.Message.Gold}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class CheckCrate : Validator<BuyCrate> {
    public override Error? Validate(IEnvelope<BuyCrate> envelope) =>
        envelope.Message.Count > 0 ? null : new Error("crate.count", "Buy one crate or more.");
}

public sealed class AuditCrate(Lines lines) : Reaction<BuyCrate>, IAudit {
    public override Task<Result> HandleAsync(IEnvelope<BuyCrate> envelope) {
        lines.Add($"audit:{envelope.Message.Count}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class BuyCrateResponder(Lines lines, IBus bus) : Responder<BuyCrate, Crate>, IBuy {
    public override async Task<Result<Crate>> HandleAsync(IEnvelope<BuyCrate> envelope) {
        lines.Add($"buy:{envelope.Message.Count}");
        await bus.Publish(new CrateSpent(envelope.Message.Count * 10));
        return new Crate(envelope.Message.Count);
    }
}
