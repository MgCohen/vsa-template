namespace Bus.Tests.Flow.FromOriginal;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class FromOriginalTests {
    static readonly TimeSpan wait = TimeSpan.FromSeconds(5);

    [Test]
    public async Task F2_a_pipeline_3_with_FromOriginal_gets_the_original_message_after_a_change_that_pipeline_2_saw_and_pipeline_4_keeps_it() {
        await using var bus = TestBus.Start(
            new OriginalModule(),
            new PipelineBuilder<Coin>().Where<IBehaviour, IFourth>(),
            new PipelineBuilder<Coin>().Where<IBehaviour, IThird>().FromOriginal().SetPriority(1),
            new PipelineBuilder<Coin>().Where<IBehaviour, ISecond>().SetPriority(2),
            new PipelineBuilder<Coin>().Where<IBehaviour, IFirst>().SetPriority(3));

        var result = await bus.Publish(new Coin(1));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:5", "second:5", "third:1", "fourth:1" }));
    }

    [Test]
    public async Task F2_an_AcrossScopes_pipeline_with_FromOriginal_gives_the_original_message_to_each_joined_scope() {
        using var services = new ServiceCollection()
            .AddSingleton(new AppTypes(new FixedModules(new OriginalModule())))
            .AddSingleton<Lines>()
            .AddSingleton(new ViewCount(2))
            .AddScoped<ScopeName>()
            .AddPipeline(new PipelineBuilder<Token>().Where<IBehaviour, IFirst>().SetPriority(1))
            .AddPipeline(new PipelineBuilder<Token>().Where<IBehaviour, IView>().AcrossScopes().FromOriginal())
            .BuildServiceProvider();
        using var a = services.CreateScope();
        using var b = services.CreateScope();
        using var joinedA = Join(a, "a");
        using var joinedB = Join(b, "b");

        var result = await a.ServiceProvider.GetRequiredService<IBus>().Publish(new Token(1));
        await services.GetRequiredService<ViewCount>().Reached.WaitAsync(wait);

        var lines = services.GetRequiredService<Lines>().All;
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(lines.Take(2), Is.EqualTo(new[] { "change:a:5", "view:a:11" }));
        Assert.That(lines.Skip(2), Is.EqualTo(new[] { "view:b:11" }));
    }

    static IDisposable Join(IServiceScope scope, string name) {
        scope.ServiceProvider.GetRequiredService<ScopeName>().Name = name;
        return scope.ServiceProvider.JoinRouter();
    }
}

public sealed class OriginalModule : Module;

public interface IFirst;

public interface ISecond;

public interface IThird;

public interface IFourth;

public interface IView;

public sealed class ScopeName {
    public string Name { get; set; } = "";
}

public sealed class ViewCount(int expected) {
    readonly TaskCompletionSource reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    int count;

    public Task Reached => reached.Task;

    public void Add() {
        if (Interlocked.Increment(ref count) == expected) {
            reached.TrySetResult();
        }
    }
}

public sealed record Coin(int Value) : IMessage;

public sealed record Token(int Value) : IMessage;

public sealed class FourthCoin(Lines lines) : Reaction<Coin>, IFourth {
    public override Task<Result> HandleAsync(IEnvelope<Coin> envelope) {
        lines.Add($"fourth:{envelope.Message.Value}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class ThirdCoin(Lines lines) : Reaction<Coin>, IThird {
    public override Task<Result> HandleAsync(IEnvelope<Coin> envelope) {
        lines.Add($"third:{envelope.Message.Value}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class SecondCoin(Lines lines) : Reaction<Coin>, ISecond {
    public override Task<Result> HandleAsync(IEnvelope<Coin> envelope) {
        lines.Add($"second:{envelope.Message.Value}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class FirstCoin(Lines lines) : Reaction<Coin>, IFirst {
    public override Task<Result> HandleAsync(IEnvelope<Coin> envelope) {
        lines.Add($"first:{envelope.Message.Value}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class ChangeCoin : BeforeHook<Coin>, IFirst {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task<Coin> BeforeAsync(IEnvelope<Coin> envelope) =>
        Task.FromResult(envelope.Message with { Value = 5 });
}

public sealed class ViewToken(Lines lines, ScopeName scope, ViewCount count) : Reaction<Token>, IView {
    public override Task<Result> HandleAsync(IEnvelope<Token> envelope) {
        lines.Add($"view:{scope.Name}:{envelope.Message.Value}");
        count.Add();
        return Task.FromResult(Result.Success);
    }
}

public sealed class ChangeToken(Lines lines, ScopeName scope) : Reaction<Token>, IFirst {
    public override Task<Result> HandleAsync(IEnvelope<Token> envelope) {
        lines.Add($"change:{scope.Name}:{envelope.Message.Value}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class ChangeTokenBefore : BeforeHook<Token>, IFirst {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task<Token> BeforeAsync(IEnvelope<Token> envelope) =>
        Task.FromResult(envelope.Message with { Value = 5 });
}

public sealed class ViewTokenBefore : BeforeHook<Token>, IView {
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task<Token> BeforeAsync(IEnvelope<Token> envelope) =>
        Task.FromResult(envelope.Message with { Value = envelope.Message.Value + 10 });
}
