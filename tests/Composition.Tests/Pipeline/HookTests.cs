namespace Composition.Tests.Pipeline;

using Composition.Tests.Pipeline.Hooked;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;

public sealed class HookTests {
    [Test]
    public async Task The_hooks_of_a_request_run_one_time_around_its_handler() {
        using var app = new TestApp(new HookedModule()).Build();
        await using var scope = app.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Ask("hi"), default);

        Assert.That(result.Value?.Text, Is.EqualTo("hi!"));
        Assert.That(app.Services.GetRequiredService<HookLog>().Lines,
            Is.EqualTo(new[] { "before:Ask", "handle:hi!", "after:Ask:hi!" }));
    }

    [Test]
    public async Task The_hooks_of_a_command_run_one_time_around_its_handler() {
        using var app = new TestApp(new HookedModule()).Build();
        await using var scope = app.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Poke(1), default);

        Assert.That(result.Value, Is.EqualTo(2));
        Assert.That(app.Services.GetRequiredService<HookLog>().Lines,
            Is.EqualTo(new[] { "before:Poke", "handle:2", "after:command:Poke:True", "after:Poke:2" }));
    }

    [Test]
    public async Task The_hooks_of_an_event_run_one_time_around_its_handler() {
        using var app = new TestApp(new HookedModule()).Build();
        await using var scope = app.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Knocked("front"), default);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(app.Services.GetRequiredService<HookLog>().Lines,
            Is.EqualTo(new[] { "before:Knocked", "handle:front", "after:Knocked:True" }));
    }

    [Test]
    public async Task A_hook_of_one_command_does_not_run_for_another_command_and_a_hook_of_each_command_does() {
        using var app = new TestApp(new HookedModule()).Build();
        await using var scope = app.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Prod(), default);

        Assert.That(app.Services.GetRequiredService<HookLog>().Lines,
            Is.EqualTo(new[] { "handle:Prod", "after:command:Prod:True" }));
    }
}
