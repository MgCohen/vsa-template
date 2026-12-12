namespace Composition.Fixtures.DefaultOnly;

using Composition.Tests.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class DefaultOnlyModule : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton<DefaultOnlyLog>();
}

public sealed class DefaultOnlyLog {
    public List<string> Lines { get; } = [];
}

public sealed record Hooked : IMessage;

public sealed class HookedCheck(DefaultOnlyLog log) : Validator<Hooked> {
    public override Error? Validate(IEnvelope<Hooked> envelope) {
        log.Lines.Add(nameof(HookedCheck));
        return null;
    }
}

public sealed class HookedBeforeHook(DefaultOnlyLog log) : BeforeHook<Hooked> {
    public override Task<Hooked> BeforeAsync(IEnvelope<Hooked> envelope) {
        log.Lines.Add(nameof(HookedBeforeHook));
        return Task.FromResult(envelope.Message);
    }
}

public sealed class HookedReaction(DefaultOnlyLog log) : ITestReaction<Hooked> {
    public Task<Result> HandleAsync(IEnvelope<Hooked> envelope) {
        log.Lines.Add(nameof(HookedReaction));
        return Task.FromResult(Result.Success);
    }
}

public sealed class HookedAfterHook(DefaultOnlyLog log) : AfterHook<Hooked> {
    public override Task AfterAsync(IEnvelope<Hooked> envelope, IMessageResult outcome) {
        log.Lines.Add(nameof(HookedAfterHook));
        return Task.CompletedTask;
    }
}
