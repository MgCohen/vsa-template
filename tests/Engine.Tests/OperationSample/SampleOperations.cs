namespace Engine.Tests.OperationSample;

using Operations.Commands;
using Operations.Domain.Shared;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Commands;

public sealed class OperationSampleModule : Module;

public sealed record SampleReport(IReadOnlyList<Finding> Findings) : IOperationResult;

public sealed record CountSample : JobOperation<SampleReport>;

public sealed record BrokenSample : JobOperation<SampleReport>;

public sealed class CountSampleHandler : CommandHandler<CountSample, SampleReport> {
    public override Task<Result<SampleReport>> HandleAsync(IEnvelope<CountSample> envelope) =>
        Task.FromResult<Result<SampleReport>>(new SampleReport([new Finding("S7", FindingSeverity.Info, "The sample counted.")]));
}

public sealed class BrokenSampleHandler : CommandHandler<BrokenSample, SampleReport> {
    public override Task<Result<SampleReport>> HandleAsync(IEnvelope<BrokenSample> envelope) =>
        throw new InvalidOperationException("The sample breaks.");
}
