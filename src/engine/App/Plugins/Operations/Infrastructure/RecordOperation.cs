namespace Operations.Infrastructure;

using Microsoft.Extensions.DependencyInjection;
using Operations.Commands;
using Operations.Domain.Shared;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class RecordOperation<TResult> : AfterHook<JobOperation<TResult>> {
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override int Priority => int.MinValue;

    public override Task AfterAsync(IEnvelope<JobOperation<TResult>> envelope, IMessageResult outcome) {
        envelope.Services.GetRequiredService<OperationLog>().Add(Findings(envelope));
        return Task.CompletedTask;
    }

    static IEnumerable<Finding> Findings(IEnvelope<JobOperation<TResult>> envelope) {
        var step = OperationNames.Of(envelope.Message);
        if (envelope is Envelope { Exception: { } exception }) {
            return [
                new Finding(RunCodes.CouldNotRun, FindingSeverity.Error, $"{step} could not run: {exception.Message}"),
            ];
        }
        if (envelope.Error is { } error) {
            return [new Finding(error.Code, FindingSeverity.Error, error.Message)];
        }
        return envelope.Result?.Value is IOperationResult result ? result.Findings : [];
    }
}
