namespace Umpire.Messages.Handlers;

using Umpire.Kernels;
using Umpire.Messages.Contracts;

sealed class BusSettings : IDispatchClose {
    internal ThrowStop ThrowStop { get; set; } = ThrowStop.Handler;

    internal PipelineDefinition? DefaultPipeline { get; set; }

    internal bool WithoutDefaultPipeline { get; set; }

    public Type Message => typeof(IMessage);

    public IReadOnlyList<Type> ClosedServices => WithoutDefaultPipeline ? [] : Fallback().ClosedServices;

    internal PipelineDefinition Fallback() =>
        WithoutDefaultPipeline ? PipelineDefinition.Default() with { Removed = true }
        : DefaultPipeline ?? PipelineDefinition.Default();
}
