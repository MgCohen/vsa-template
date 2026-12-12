namespace Bus.Tests.Samples;

using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class SampleTests {
    [Test]
    public async Task S1_a_command_runs_its_validator_its_responder_and_a_hook_of_the_publish() {
        await using var bus = TestBus.Start(new SampleModule(), new PipelineBuilder(typeof(ICommand<>)));

        var result = await bus.Publish(new BuyPack(3));

        Assert.That(result.Value, Is.EqualTo(new Receipt(3)));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "validate", "buy", "after:Success", "record:BuyPack" }));
    }

    [Test]
    public async Task S2_an_event_runs_its_reactions_with_their_hooks_in_one_pipeline_and_a_view_in_another() {
        await using var bus = TestBus.Start(new SampleModule(),
            new PipelineBuilder<IGoldChange>(),
            new PipelineBuilder<IGoldChange>().Where<IBehaviour, IView>().AcrossScopes());

        var result = await bus.Publish(new GoldChanged(5));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "wallet:5", "audit", "stats", "audit", "summary", "view" }));
    }

    [Test]
    public async Task S3_the_nearest_responder_and_the_base_reaction_run_and_the_reaction_of_the_default_pipeline_does_not() {
        await using var bus = TestBus.Start(new SampleModule(), new PipelineBuilder(typeof(ICommand<>)));

        var result = await bus.Publish(new FireballHit(9));

        Assert.That(result.Value, Is.EqualTo(new DamageResult(18)));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "fireball", "log", "summary" }));
    }

    [Test]
    public async Task S4_a_validator_reject_ends_the_publish_and_the_after_hooks_still_run() {
        await using var bus = TestBus.Start(new SampleModule(), new PipelineBuilder(typeof(ICommand<>)));

        var result = await bus.Publish(new BuyPack(0));

        Assert.That(result.Error, Is.EqualTo(new Error("pack.count", "A pack count is above 0.")));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "validate", "after:pack.count", "record:BuyPack" }));
    }

    [Test]
    public async Task S6_a_handler_that_publishes_runs_the_inner_publish_inside_its_own_run() {
        await using var bus = TestBus.Start(new SampleModule(),
            new PipelineBuilder(typeof(ICommand<>)),
            new PipelineBuilder<IGoldSpend>());

        var result = await bus.Publish(new BuyChest(30));

        Assert.That(result.Value, Is.EqualTo(new Receipt(1)));
        Assert.That(bus.Lines, Is.EqualTo(new[] {
            "buy", "wallet:-30", "stats", "record:GoldSpent", "after:Success", "record:BuyChest" }));
    }
}

public sealed class SampleModule : Module;

public interface ISample;

public sealed class RecordEvents(Lines lines) : AfterHook<ISample> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<ISample> envelope, IMessageResult outcome) {
        lines.Add($"record:{envelope.Message.GetType().Name}");
        return Task.CompletedTask;
    }
}

public sealed record Receipt(int Count);

public sealed record BuyPack(int Count) : ICommand<Receipt>, ISample;

public sealed class BuyPackValidator(Lines lines) : Validator<BuyPack> {
    public override Error? Validate(IEnvelope<BuyPack> envelope) {
        lines.Add("validate");
        return envelope.Message.Count <= 0 ? new Error("pack.count", "A pack count is above 0.") : null;
    }
}

public sealed class BuyPackHandler(Lines lines) : Responder<BuyPack, Receipt> {
    public override Task<Result<Receipt>> HandleAsync(IEnvelope<BuyPack> envelope) {
        lines.Add("buy");
        return Task.FromResult<Result<Receipt>>(new Receipt(envelope.Message.Count));
    }
}

public sealed class BuyPackAfter(Lines lines) : AfterHook<BuyPack> {
    public override Task AfterAsync(IEnvelope<BuyPack> envelope, IMessageResult outcome) {
        lines.Add($"after:{outcome.Error?.Code ?? "Success"}");
        return Task.CompletedTask;
    }
}

public interface IGoldChange : IMessage;

public interface IView;

public sealed record GoldChanged(int Amount) : IGoldChange;

public sealed class UpdateWallet(Lines lines) : Reaction<GoldChanged> {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<GoldChanged> envelope) =>
        Log.Line(lines, $"wallet:{envelope.Message.Amount}");
}

public sealed class UpdateStats(Lines lines) : Reaction<GoldChanged> {
    public override Task<Result> HandleAsync(IEnvelope<GoldChanged> envelope) => Log.Line(lines, "stats");
}

public sealed class WalletView(Lines lines) : Reaction<GoldChanged>, IView {
    public override Task<Result> HandleAsync(IEnvelope<GoldChanged> envelope) => Log.Line(lines, "view");
}

public sealed class GoldAudit(Lines lines) : AfterHook<IGoldChange> {
    public override Task AfterAsync(IEnvelope<IGoldChange> envelope, IMessageResult outcome) {
        lines.Add("audit");
        return Task.CompletedTask;
    }
}

public sealed class GoldSummary(Lines lines) : AfterHook<IGoldChange> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<IGoldChange> envelope, IMessageResult outcome) {
        lines.Add("summary");
        return Task.CompletedTask;
    }
}

public sealed record DamageResult(int Amount);

public interface IDamage;

public interface ICritical : IMessage;

public record DamageDealt(int Amount) : ICommand<DamageResult>, IDamage;

public sealed record FireballHit(int Amount) : DamageDealt(Amount), ICritical;

public sealed class DamageHandler(Lines lines) : Responder<DamageDealt, DamageResult> {
    public override Task<Result<DamageResult>> HandleAsync(IEnvelope<DamageDealt> envelope) {
        lines.Add("damage");
        return Task.FromResult<Result<DamageResult>>(new DamageResult(envelope.Message.Amount));
    }
}

public sealed class FireballHandler(Lines lines) : Responder<FireballHit, DamageResult> {
    public override Task<Result<DamageResult>> HandleAsync(IEnvelope<FireballHit> envelope) {
        lines.Add("fireball");
        return Task.FromResult<Result<DamageResult>>(new DamageResult(envelope.Message.Amount * 2));
    }
}

public sealed class ShowCritical(Lines lines) : Reaction<ICritical> {
    public override Task<Result> HandleAsync(IEnvelope<ICritical> envelope) => Log.Line(lines, "critical");
}

public sealed class DamageLog(Lines lines) : Reaction<DamageDealt> {
    public override Task<Result> HandleAsync(IEnvelope<DamageDealt> envelope) => Log.Line(lines, "log");
}

public sealed class DamageSummary(Lines lines) : AfterHook<IDamage> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<IDamage> envelope, IMessageResult outcome) {
        lines.Add("summary");
        return Task.CompletedTask;
    }
}

public sealed record BuyChest(int Price) : ICommand<Receipt>, ISample;

public interface IGoldSpend : IMessage;

public sealed record GoldSpent(int Amount) : IGoldSpend, ISample;

public sealed class BuyChestHandler(Lines lines, IBus bus) : Responder<BuyChest, Receipt> {
    public override async Task<Result<Receipt>> HandleAsync(IEnvelope<BuyChest> envelope) {
        lines.Add("buy");
        await bus.Publish(new GoldSpent(-envelope.Message.Price));
        return new Receipt(1);
    }
}

public sealed class BuyChestAfter(Lines lines) : AfterHook<BuyChest> {
    public override Task AfterAsync(IEnvelope<BuyChest> envelope, IMessageResult outcome) {
        lines.Add($"after:{outcome.Error?.Code ?? "Success"}");
        return Task.CompletedTask;
    }
}

public sealed class SpendWallet(Lines lines) : Reaction<GoldSpent> {
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<GoldSpent> envelope) =>
        Log.Line(lines, $"wallet:{envelope.Message.Amount}");
}

public sealed class SpendStats(Lines lines) : Reaction<GoldSpent> {
    public override Task<Result> HandleAsync(IEnvelope<GoldSpent> envelope) => Log.Line(lines, "stats");
}

static class Log {
    internal static Task<Result> Line(Lines lines, string line) {
        lines.Add(line);
        return Task.FromResult(Result.Success);
    }
}
