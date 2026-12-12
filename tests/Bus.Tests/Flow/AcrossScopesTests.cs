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
            .AddScoped<ScopeName>()
            .AddPipeline(new PipelineBuilder<Tock>().AcrossScopes())
            .BuildServiceProvider();
        using var a = services.CreateScope();
        using var b = services.CreateScope();
        using var joinedA = Join(a, "a");
        using var joinedB = Join(b, "b");

        var result = await a.ServiceProvider.GetRequiredService<IBus>().Publish(new Tock());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await LinesAsync(services, 4), Is.EqualTo(new[] { "react:a", "hook:a", "react:b", "hook:b" }));
    }

    static IDisposable Join(IServiceScope scope, string name) {
        scope.ServiceProvider.GetRequiredService<ScopeName>().Name = name;
        return scope.ServiceProvider.JoinRouter();
    }

    static async Task<IReadOnlyList<string>> LinesAsync(ServiceProvider services, int count) {
        var lines = services.GetRequiredService<Lines>();
        var end = DateTime.UtcNow + wait;
        while (lines.All.Count < count && DateTime.UtcNow < end) {
            await Task.Delay(10);
        }
        return lines.All;
    }
}

public sealed class AcrossModule : Module;

public sealed class ScopeName {
    public string Name { get; set; } = "";
}

public sealed record Tock : IMessage;

public sealed class TockReaction(Lines lines, ScopeName scope) : Reaction<Tock> {
    public override Task<Result> HandleAsync(IEnvelope<Tock> envelope) {
        lines.Add($"react:{scope.Name}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class TockAfter(Lines lines, ScopeName scope) : AfterHook<Tock> {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<Tock> envelope, IMessageResult outcome) {
        lines.Add($"hook:{scope.Name}");
        return Task.CompletedTask;
    }
}
