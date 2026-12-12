namespace Engine.Tests.OperationHooks;

using Microsoft.Extensions.DependencyInjection;
using Operations.Commands;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Commands;

public sealed record ProbeOperation : JobOperation<int>;

public sealed record FaultOperation : JobOperation<int>;

public sealed record OtherCommand : ICommand<int>;

public sealed class ProbeOperationHandler : CommandHandler<ProbeOperation, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<ProbeOperation> envelope) => Task.FromResult<Result<int>>(7);
}

public sealed class FaultOperationHandler : CommandHandler<FaultOperation, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<FaultOperation> envelope) =>
        throw new InvalidOperationException("The probe fails.");
}

public sealed class OtherCommandHook(HookCalls calls) : AfterHook<OtherCommand, int> {
    public override Task AfterAsync(IEnvelope<OtherCommand> envelope, Result<int> outcome) {
        calls.Lines.Add("other");
        return Task.CompletedTask;
    }
}

public sealed class EachCommandHook(IServiceProvider services) : AfterHook<ICommand> {
    public override Task AfterAsync(IEnvelope<ICommand> envelope, IMessageResult outcome) {
        services.GetService<HookCalls>()?.Lines.Add($"command:{envelope.Message.GetType().Name}");
        return Task.CompletedTask;
    }
}
