namespace Composition.Tests.Pipeline.Hooked;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Commands;

public sealed record Poke(int Times) : ICommand<int>;

public sealed record Prod : ICommand<int>;

public sealed class PokeHandler(HookLog log) : CommandHandler<Poke, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<Poke> envelope) {
        log.Lines.Add($"handle:{envelope.Message.Times}");
        return Task.FromResult<Result<int>>(envelope.Message.Times);
    }
}

public sealed class ProdHandler(HookLog log) : CommandHandler<Prod, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<Prod> envelope) {
        log.Lines.Add("handle:Prod");
        return Task.FromResult<Result<int>>(0);
    }
}

public sealed class BeforePokeHook(HookLog log) : BeforeHook<Poke> {
    public override Task<Poke> BeforeAsync(IEnvelope<Poke> envelope) {
        log.Lines.Add("before:Poke");
        return Task.FromResult(envelope.Message with { Times = envelope.Message.Times + 1 });
    }
}

public sealed class AfterPokeHook(HookLog log) : AfterHook<Poke, int> {
    public override Task AfterAsync(IEnvelope<Poke> envelope, Result<int> outcome) {
        log.Lines.Add($"after:Poke:{outcome.Value}");
        return Task.CompletedTask;
    }
}

public sealed class AfterEachCommandHook(IServiceProvider services) : AfterHook<ICommand> {
    public override Task AfterAsync(IEnvelope<ICommand> envelope, IMessageResult outcome) {
        services.GetService<HookLog>()?.Lines.Add($"after:command:{envelope.Message.GetType().Name}:{outcome.IsSuccess}");
        return Task.CompletedTask;
    }
}
