namespace Composition.Tests.Bus.Samples;

using Composition.Tests.Pipeline;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class SamplesModule : Module;

public sealed class SampleLines {
    public List<string> Lines { get; } = [];
}

public interface ISample : IMessage;

public sealed record Receipt(int Count);

public sealed record BuyPack(int Count) : ICommand<Receipt>, ISample;

public interface IGoldChange : IMessage;

public sealed record GoldChanged(int Amount) : IGoldChange, ISample;

public sealed class BuyPackValidator(SampleLines lines) : Validator<BuyPack> {
    public override Error? Validate(IEnvelope<BuyPack> envelope) {
        lines.Lines.Add("validate");
        return envelope.Message.Count <= 0 ? new Error("pack.count", "A pack count is above 0.") : null;
    }
}

public sealed class BuyPackHandler(SampleLines lines, IBus bus) : ITestHandler<BuyPack, Receipt> {
    public async Task<Result<Receipt>> HandleAsync(IEnvelope<BuyPack> envelope) {
        lines.Lines.Add("buy");
        await bus.Publish(new GoldChanged(-30));
        return new Receipt(envelope.Message.Count);
    }
}

public sealed class BuyPackAfter(SampleLines lines) : AfterHook<BuyPack> {
    public override Task AfterAsync(IEnvelope<BuyPack> envelope, IMessageResult outcome) {
        lines.Lines.Add($"after:{(outcome.IsSuccess ? "Success" : outcome.Error!.Code)}");
        return Task.CompletedTask;
    }
}

public sealed class UpdateWallet(SampleLines lines) : ITestReaction<GoldChanged> {
    public Task<Result> HandleAsync(IEnvelope<GoldChanged> envelope) {
        lines.Lines.Add($"wallet:{envelope.Message.Amount}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class UpdateStats(SampleLines lines) : ITestReaction<GoldChanged> {
    public Task<Result> HandleAsync(IEnvelope<GoldChanged> envelope) {
        lines.Lines.Add("stats");
        return Task.FromResult(Result.Success);
    }
}

public sealed record DamageResult(int Amount);

public interface IDamage;

public interface ICritical : IMessage;

public record DamageDealt(int Amount) : ICommand<DamageResult>, IDamage, ISample;

public sealed record FireballHit(int Amount) : DamageDealt(Amount), ICritical;

public sealed class DamageHandler(SampleLines lines) : ITestHandler<DamageDealt, DamageResult> {
    public Task<Result<DamageResult>> HandleAsync(IEnvelope<DamageDealt> envelope) {
        lines.Lines.Add("damage");
        return Task.FromResult<Result<DamageResult>>(new DamageResult(envelope.Message.Amount));
    }
}

public sealed class FireballHandler(SampleLines lines) : ITestHandler<FireballHit, DamageResult> {
    public Task<Result<DamageResult>> HandleAsync(IEnvelope<FireballHit> envelope) {
        lines.Lines.Add("fireball");
        return Task.FromResult<Result<DamageResult>>(new DamageResult(envelope.Message.Amount * 2));
    }
}

public sealed class DamageLog(SampleLines lines) : ITestReaction<DamageDealt> {
    public Task<Result> HandleAsync(IEnvelope<DamageDealt> envelope) {
        lines.Lines.Add("log");
        return Task.FromResult(Result.Success);
    }
}

public sealed class ShowCritical(SampleLines lines) : ITestReaction<ICritical> {
    public Task<Result> HandleAsync(IEnvelope<ICritical> envelope) {
        lines.Lines.Add("critical");
        return Task.FromResult(Result.Success);
    }
}

public sealed class RecordEvents(SampleLines lines) : AfterHook<ISample> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<ISample> envelope, IMessageResult outcome) {
        lines.Lines.Add($"record:{envelope.Message.GetType().Name}");
        return Task.CompletedTask;
    }
}

public sealed class GoldAudit(SampleLines lines) : AfterHook<IGoldChange> {
    public override Task AfterAsync(IEnvelope<IGoldChange> envelope, IMessageResult outcome) {
        lines.Lines.Add("audit");
        return Task.CompletedTask;
    }
}

public sealed class GoldSummary(SampleLines lines) : AfterHook<IGoldChange> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<IGoldChange> envelope, IMessageResult outcome) {
        lines.Lines.Add("summary");
        return Task.CompletedTask;
    }
}

public sealed class DamageSummary(SampleLines lines) : AfterHook<IDamage> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<IDamage> envelope, IMessageResult outcome) {
        lines.Lines.Add("summary");
        return Task.CompletedTask;
    }
}
