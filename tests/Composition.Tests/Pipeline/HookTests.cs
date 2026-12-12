namespace Composition.Tests.Pipeline;

using Composition.Tests.Pipeline.Hooked;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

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
    public async Task The_hooks_of_a_command_run_around_its_handler_the_nearest_type_first() {
        using var app = new TestApp(new HookedModule()).Build();
        await using var scope = app.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Poke(1), default);

        Assert.That(result.Value, Is.EqualTo(2));
        Assert.That(app.Services.GetRequiredService<HookLog>().Lines,
            Is.EqualTo(new[] { "before:Poke", "handle:2", "after:Poke:2", "after:command:Poke:True" }));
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
    public async Task A_request_with_no_handler_runs_no_hook_and_gives_the_no_handler_error() {
        using var app = new TestApp(new HookedModule()).Build();
        await using var scope = app.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Unanswered(), default);

        Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
        Assert.That(app.Services.GetRequiredService<HookLog>().Lines, Is.Empty);
    }

    [Test]
    public async Task A_hook_of_each_message_runs_in_a_kind_pipeline_and_in_the_default_pipeline() {
        using var app = new TestApp(new HookedModule()).Build();
        await using var scope = app.Services.CreateAsyncScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();

        await bus.Publish(new Poke(1), default);
        await bus.Publish(new Bare(), default);

        Assert.That(app.Services.GetRequiredService<HookLog>().Lines, Does.Contain("handle:Bare"));
        Assert.That(app.Services.GetRequiredService<MessageHookLog>().Lines, Is.EqualTo(new[] { "Poke", "Bare" }));
    }

    [Test]
    public async Task A_class_that_is_a_hook_and_a_handler_runs_as_both() {
        using var app = new TestApp(new HookedModule())
            .With(services => services.AddPipeline(new PipelineBuilder<Chimed>()))
            .Build();
        await using var scope = app.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Chimed(), default);

        Assert.That(app.Services.GetRequiredService<HookLog>().Lines, Is.EqualTo(new[] { "hook:Chimed", "handle:Chimed" }));
    }

    [Test]
    public async Task A_built_pipeline_with_a_listed_handler_takes_no_scanned_handler() {
        using var app = new TestApp(new HookedModule()).Build();
        await using var scope = app.Services.CreateAsyncScope();
        var listed = new PipelineBuilder<Twice>().Handlers(typeof(FirstTwiceHandler)).Build(scope.ServiceProvider);
        var scanned = new PipelineBuilder<Twice>().Build(scope.ServiceProvider);
        var log = app.Services.GetRequiredService<HookLog>();

        await listed.SendAsync(new Twice());
        var fromListed = log.Lines.ToList();
        log.Lines.Clear();
        await scanned.SendAsync(new Twice());

        Assert.That(fromListed, Is.EqualTo(new[] { "first" }));
        Assert.That(log.Lines, Is.EquivalentTo(new[] { "first", "second" }));
    }

    [Test]
    public async Task A_hook_runs_in_each_reached_pipeline_and_a_wider_pipeline_gets_the_changed_message() {
        using var app = HopApp();
        await using var scope = app.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Hopped(1, false), default);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(app.Services.GetRequiredService<HookLog>().Lines,
            Is.EqualTo(new[] { "before:Hopped", "hop:2", "after:Hopped:True", "before:Hopped", "move:3", "after:Hopped:True" }));
    }

    [Test]
    public async Task An_after_hook_gets_the_outcome_of_its_local_run_and_the_error_of_a_wider_pipeline_is_the_result() {
        using var app = HopApp();
        await using var scope = app.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Hopped(1, true), default);

        Assert.That(result.Error?.Code, Is.EqualTo(MovedHandler.TripCode));
        Assert.That(app.Services.GetRequiredService<HookLog>().Lines,
            Is.EqualTo(new[] { "before:Hopped", "hop:2", "after:Hopped:True", "before:Hopped", "move:3", "after:Hopped:False" }));
    }

    static TestBuild HopApp() => new TestApp(new HookedModule())
        .With(services => services
            .AddPipeline(new PipelineBuilder<Hopped>())
            .AddPipeline(new PipelineBuilder<Moved>()))
        .Build();
}
