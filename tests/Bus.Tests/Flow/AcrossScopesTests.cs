namespace Bus.Tests.Flow.AcrossScopes;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class AcrossScopesTests {
    static readonly TimeSpan wait = TimeSpan.FromSeconds(5);

    [Test]
    public async Task F6_AcrossScopes_runs_the_local_run_again_in_each_joined_scope_with_its_hooks() {
        using var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new AcrossModule())))
            .AddSingleton<Lines>()
            .AddSingleton(new HookCount(3))
            .AddScoped<ScopeName>()
            .AddPipeline(new PipelineBuilder<Tock>().AcrossScopes())
            .BuildServiceProvider();
        using var a = services.CreateScope();
        using var b = services.CreateScope();
        using var c = services.CreateScope();
        using var joinedA = Join(a, "a");
        using var joinedB = Join(b, "b");
        using var joinedC = Join(c, "c");

        var result = await a.ServiceProvider.GetRequiredService<IBus>().Publish(new Tock());
        await services.GetRequiredService<HookCount>().Reached.WaitAsync(wait);

        var lines = services.GetRequiredService<Lines>().All;
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(lines.Take(2), Is.EqualTo(new[] { "react:a", "hook:a" }));
        Assert.That(lines.Where(l => l.EndsWith(":b", StringComparison.Ordinal)), Is.EqualTo(new[] { "react:b", "hook:b" }));
        Assert.That(lines.Where(l => l.EndsWith(":c", StringComparison.Ordinal)), Is.EqualTo(new[] { "react:c", "hook:c" }));
        Assert.That(lines, Has.Count.EqualTo(6));
    }

    static IDisposable Join(IServiceScope scope, string name) {
        scope.ServiceProvider.GetRequiredService<ScopeName>().Name = name;
        return scope.ServiceProvider.JoinRouter();
    }
}

public sealed class AcrossModule : Module;

public sealed class ScopeName {
    public string Name { get; set; } = "";
}

public sealed class HookCount(int expected) {
    readonly TaskCompletionSource reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    int count;

    public Task Reached => reached.Task;

    public void Add() {
        if (Interlocked.Increment(ref count) == expected) {
            reached.TrySetResult();
        }
    }
}

public sealed record Tock : IMessage;

public sealed class TockReaction(Lines lines, ScopeName scope) : Reaction<Tock> {
    public override Task<Result> HandleAsync(IEnvelope<Tock> envelope) {
        lines.Add($"react:{scope.Name}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class TockAfter(Lines lines, ScopeName scope, HookCount count) : AfterHook<Tock> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<Tock> envelope, IMessageResult outcome) {
        lines.Add($"hook:{scope.Name}");
        count.Add();
        return Task.CompletedTask;
    }
}
