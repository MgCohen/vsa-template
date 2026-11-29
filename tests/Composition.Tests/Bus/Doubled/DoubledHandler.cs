namespace Composition.Tests.Bus.Doubled;

using Composition.Tests.Pipeline;
using Umpire.Messages.Contracts;

public sealed class DoubledHandler : ITestHandler<DoubledEvent> {
    public Task<IMessageResult> RunAsync(IEnvelope<DoubledEvent> envelope) =>
        Task.FromResult<IMessageResult>((Result<Unit>)Unit.Value);
}
