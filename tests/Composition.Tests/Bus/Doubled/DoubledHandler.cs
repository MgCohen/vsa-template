namespace Composition.Tests.Bus.Doubled;

using Composition.Tests.Pipeline;
using Umpire.Messages.Contracts;

public sealed class DoubledHandler : ITestHandler<DoubledEvent, Unit> {
    public Task<Result<Unit>> HandleAsync(IEnvelope<DoubledEvent> envelope) =>
        Task.FromResult<Result<Unit>>(Unit.Value);
}
