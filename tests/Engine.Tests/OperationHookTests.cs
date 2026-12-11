namespace Engine.Tests;

using Engine.Tests.OperationHooks;
using Microsoft.Extensions.DependencyInjection;
using Operations.Commands;
using Umpire.Kernels;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Commands;

public sealed class OperationHookTests {
    [Test]
    public async Task A_job_operation_runs_the_hook_of_each_command_and_not_the_hook_of_another_command() {
        using var services = new ServiceCollection()
            .AddSingleton<HookCalls>()
            .AddSingleton(new AppTypes(new FixedModules(new OperationHooksModule())))
            .BuildServiceProvider();
        var pipeline = new PipelineBuilder(typeof(JobOperation<>)).SingleHandler().EndsRun().CallsCommandHandlers()
            .Build(services);

        var result = await pipeline.SendAsync<int>(new ProbeOperation());

        Assert.That(result.Value, Is.EqualTo(7));
        Assert.That(services.GetRequiredService<HookCalls>().Lines, Is.EqualTo(new[] { "command:ProbeOperation" }));
    }
}
