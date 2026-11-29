namespace Operations;

using Microsoft.Extensions.DependencyInjection;
using Operations.Contracts.Commands;
using Operations.Infrastructure;
using Umpire.Vsa.Composition;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Handlers.Commands;

public sealed class OperationsPlugin : Plugin {
    protected override void Configure(IServiceCollection services) {
        services.AddScoped<OperationLog>();
        services.AddScoped<RunOptions>();
        services.AddPipeline(new PipelineBuilder(typeof(JobOperation<>))
            .HandlersOf(typeof(CommandHandler<,>))
            .SingleHandler()
            .EndsRun()
            .CallsCommandHandlers()
            .Runner<OperationRunner>()
            .AfterStep<RecordOperation>());
    }
}
