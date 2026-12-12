namespace Rules.Tests.Pay;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Commands;

public sealed record PayCommand(int Gold) : ICommand<int>;

public sealed class PayLog {
    public List<string> Lines { get; } = [];
}

public sealed class PayModule : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton<PayLog>();
}

public sealed class PayAfter(PayLog log) : AfterHook<PayCommand> {
    public override Task AfterAsync(IEnvelope<PayCommand> envelope, IMessageResult outcome) {
        log.Lines.Add("after");
        return Task.CompletedTask;
    }
}

public sealed class PayBefore(PayLog log) : BeforeHook<PayCommand> {
    public override Task<PayCommand> BeforeAsync(IEnvelope<PayCommand> envelope) {
        log.Lines.Add("before");
        return Task.FromResult(envelope.Message);
    }
}

public sealed class PayHandler(PayLog log) : CommandHandler<PayCommand, int> {
    public override Task<Result<int>> HandleAsync(IEnvelope<PayCommand> envelope) {
        log.Lines.Add("pay:respond");
        return Task.FromResult<Result<int>>(envelope.Message.Gold * 2);
    }
}

public sealed class PayCheck(PayLog log) : Validator<PayCommand> {
    public override Error? Validate(IEnvelope<PayCommand> envelope) {
        log.Lines.Add("validate");
        return envelope.Message.Gold > 0 ? null : new Error("pay.gold", "Pay one gold or more.");
    }
}
