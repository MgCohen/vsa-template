namespace Arena;

using Arena.Slices.Duel;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Commands;
using Umpire.Kernels;

public sealed class ArenaModule : Module {
    protected override void Configure(IServiceCollection services) {
        services.AddSingleton<ArenaLog>();
        services.AddPipeline(new PipelineBuilder(typeof(ArenaCommand<>))
            .SingleHandler()
            .EndsRun()
            .CallsCommandHandlers()
            .BeforeStep<TagStep>()
            .AfterStep<AuditStep>());
    }
}
