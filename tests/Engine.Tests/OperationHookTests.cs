namespace Engine.Tests;

using Engine.Tests.OperationHooks;
using Microsoft.Extensions.DependencyInjection;
using Operations.Commands;
using Umpire.Kernels;
using Umpire.Messages.Handlers;

public sealed class OperationHookTests {
    [Test]
    public async Task A_job_operation_pipeline_runs_the_hook_of_each_command_and_not_the_hook_of_another_command() {
        var calls = new HookCalls();
        using var services = new ServiceCollection()
            .AddSingleton(calls)
            .AddSingleton(new AppTypes(new FixedModules(new OperationHooksModule(calls))))
            .BuildServiceProvider();
        var pipeline = new PipelineBuilder(typeof(JobOperation<>)).SingleHandler().EndsRun()
            .Build(services);

        var result = await pipeline.SendAsync<int>(new ProbeOperation());

        Assert.That(result.Value, Is.EqualTo(7));
        Assert.That(calls.Lines, Is.EqualTo(new[] { "command:ProbeOperation" }));
    }

    [Test]
    public async Task A_published_job_operation_runs_the_hook_of_each_command_one_time() {
        var calls = new HookCalls();

        var result = await EngineTestApp.Publish(
            new ProbeOperation(), [.. RunEngineTests.EngineModules(), new OperationHooksModule(calls)]);

        Assert.That(result.Value, Is.EqualTo(7));
        Assert.That(calls.Lines, Is.EqualTo(new[] { "command:ProbeOperation" }));
    }
}
