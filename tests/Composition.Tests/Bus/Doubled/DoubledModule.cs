namespace Composition.Tests.Bus.Doubled;

using Composition.Tests.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class DoubledModule : Module {
    protected override void Configure(IServiceCollection services) {
        services.AddPipeline(new PipelineBuilder<DoubledEvent>().Where<IHandler>(typeof(ITestHandler<,>)));
        services.AddPipeline(new PipelineBuilder<DoubledEvent>().Where<IHandler>(typeof(DoubledHandler)));
    }
}
