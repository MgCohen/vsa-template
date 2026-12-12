namespace Engine.Tests;

using Engine.Tests.LocalRunBus;
using Engine.Tests.OperationSample;
using Microsoft.Extensions.DependencyInjection;
using Operations.Infrastructure;
using Umpire.Messages.Contracts;

public sealed class OperationSampleTests {
    [Test]
    public async Task S7_the_operation_runner_wraps_the_responder_and_the_record_hook_runs_one_time_for_each_operation_also_when_the_bus_stops_the_local_run() {
        using var build = new EngineTestApp([.. RunEngineTests.EngineModules(), new OperationSampleModule(), new LocalRunBusModule()]).Build();
        await using var scope = build.Services.CreateAsyncScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();

        var broken = await bus.Publish(new BrokenSample(), default);
        var counted = await bus.Publish(new CountSample(), default);

        Assert.That(broken.Error, Is.EqualTo(new Error("Fault", "The sample breaks.")));
        Assert.That(counted.Value!.Findings.Select(f => f.Message), Is.EqualTo(new[] { "The sample counted." }));
        var findings = scope.ServiceProvider.GetRequiredService<OperationLog>().Findings;
        Assert.That(findings.Select(f => f.Message), Is.EqualTo(new[] { "BrokenSample could not run: The sample breaks.", "The sample counted." }));
    }
}
