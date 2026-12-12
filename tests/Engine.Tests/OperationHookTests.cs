namespace Engine.Tests;

using Engine.Tests.LocalRunBus;
using Engine.Tests.OperationHooks;
using Microsoft.Extensions.DependencyInjection;
using Operations.Commands;
using Operations.Infrastructure;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class OperationHookTests {
    [Test]
    public async Task A_job_operation_pipeline_runs_the_hook_of_each_command_and_not_the_hook_of_another_command() {
        var calls = new HookCalls();
        using var services = new ServiceCollection()
            .AddSingleton(calls)
            .AddSingleton(new AppTypes(new FixedModules(new OperationHooksModule(calls))))
            .BuildServiceProvider();
        var pipeline = new PipelineBuilder(typeof(JobOperation<>)).Build(services);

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

    [Test]
    public async Task A_job_operation_that_throws_gives_one_finding_in_the_operation_log() {
        using var build = new EngineTestApp([.. RunEngineTests.EngineModules(), new OperationHooksModule(new HookCalls())]).Build();
        await using var scope = build.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new FaultOperation(), default);

        var findings = scope.ServiceProvider.GetRequiredService<OperationLog>().Findings;
        Assert.That(findings.Select(f => f.Message), Is.EqualTo(new[] { "FaultOperation could not run: The probe fails." }));
    }

    [Test]
    public async Task With_fail_fast_a_job_operation_that_throws_gives_one_finding_and_throws() {
        using var build = new EngineTestApp([.. RunEngineTests.EngineModules(), new OperationHooksModule(new HookCalls())]).Build();
        await using var scope = build.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<RunOptions>().FailFast = true;

        Assert.ThrowsAsync<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<IBus>().Publish(new FaultOperation(), default));

        var findings = scope.ServiceProvider.GetRequiredService<OperationLog>().Findings;
        Assert.That(findings.Select(f => f.Message), Is.EqualTo(new[] { "FaultOperation could not run: The probe fails." }));
    }

    [Test]
    public async Task With_fail_fast_and_a_bus_that_stops_the_local_run_a_job_operation_that_throws_still_throws() {
        using var build = new EngineTestApp([
            .. RunEngineTests.EngineModules(), new OperationHooksModule(new HookCalls()), new LocalRunBusModule()]).Build();
        await using var scope = build.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<RunOptions>().FailFast = true;

        Assert.ThrowsAsync<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<IBus>().Publish(new FaultOperation(), default));
    }

    [Test]
    public async Task A_wider_each_publish_after_hook_that_throws_runs_before_the_record_hook_and_gives_one_finding() {
        using var build = new EngineTestApp([.. RunEngineTests.EngineModules(), new OperationHooksModule(new HookCalls())]).Build();
        await using var scope = build.Services.CreateAsyncScope();

        Assert.ThrowsAsync<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Probes.LateHookOperation(), default));

        var findings = scope.ServiceProvider.GetRequiredService<OperationLog>().Findings;
        Assert.That(findings.Select(f => f.Message), Is.EqualTo(new[] { "LateHookOperation could not run: The late hook fails." }));
    }
}
