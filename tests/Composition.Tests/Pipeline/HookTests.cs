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
    public async Task A_hook_of_one_command_does_not_run_for_another_command_and_a_hook_of_each_command_does() {
        using var app = new TestApp(new HookedModule()).Build();
        await using var scope = app.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Prod(), default);

        Assert.That(app.Services.GetRequiredService<HookLog>().Lines,
            Is.EqualTo(new[] { "handle:Prod", "after:command:Prod:True" }));
    }

    [Test]
    public async Task A_typed_after_hook_of_a_request_with_no_handler_gets_the_error() {
        using var app = new TestApp(new HookedModule()).Build();
        await using var scope = app.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Unanswered(), default);

        Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
        Assert.That(app.Services.GetRequiredService<HookLog>().Lines, Is.EqualTo(new[] { "after:Unanswered:message.no_handler" }));
    }

    [Test]
    public async Task A_hook_of_each_message_runs_in_a_kind_pipeline_and_not_in_the_default_pipeline() {
        using var app = new TestApp(new HookedModule()).Build();
        await using var scope = app.Services.CreateAsyncScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();

        await bus.Publish(new Poke(1), default);
        await bus.Publish(new Bare(), default);

        Assert.That(app.Services.GetRequiredService<HookLog>().Lines, Does.Contain("handle:Bare"));
        Assert.That(app.Services.GetRequiredService<MessageHookLog>().Lines, Is.EqualTo(new[] { "Poke" }));
    }
}
