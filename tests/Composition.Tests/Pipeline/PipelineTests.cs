namespace Composition.Tests.Pipeline;

using Arena;
using Answers;
using Answers.Slices.Answer;
using Arena.Slices.Duel;
using Arena.Slices.Finisher;
using Resources;
using Resources.Domain.Shared;
using Cards;
using Cards.Domain.Shared;
using Cards.Slices.PayCost;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Commands;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;

public sealed class PipelineTests {
    TestBuild host = null!;
    AsyncServiceScope scope;

    IBus Sender => scope.ServiceProvider.GetRequiredService<IBus>();
    IReadOnlyList<string> Log => host.Services.GetRequiredService<ArenaLog>().Lines;

    [SetUp]
    public void StartHost() {
        host = new TestApp(new ArenaModule()).Build();
        scope = host.Services.CreateAsyncScope();
    }

    [TearDown]
    public async Task StopHost() {
        await scope.DisposeAsync();
        host.Dispose();
    }

    [Test]
    public async Task A_run_goes_through_each_stage_in_order() {
        var result = await Sender.Publish(new StrikeCommand(5), default);

        Assert.That(result.Value, Is.EqualTo(4));
        var envelope = (Envelope<StrikeCommand>)result.Envelope!;
        Assert.That(envelope.State, Is.EqualTo(EnvelopeState.Accepted));
        Assert.That(envelope.Original.Damage, Is.EqualTo(5));
        Assert.That(envelope.Message.Damage, Is.EqualTo(4));
        Assert.That(Log, Is.EqualTo(new[] {
            "handle:Strike:4:arena", "audit:StrikeCommand:Accepted", "after:StrikeCommand:Accepted:0:none",
        }));
    }

    [Test]
    public async Task A_validator_rejects_the_message_before_the_handler() {
        var result = await Sender.Publish(new StrikeCommand(-1), default);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("arena.negative"));
        Assert.That(result.Envelope?.State, Is.EqualTo(EnvelopeState.Rejected));
        Assert.That(Log, Is.EqualTo(new[] { "audit:StrikeCommand:Rejected", "after:StrikeCommand:Rejected:0:none" }));
    }

    [Test]
    public async Task A_send_from_a_handler_runs_inline_with_its_parent() {
        var result = await Sender.Publish(new ComboCommand(2, 3), default);

        Assert.That(result.Value, Is.EqualTo(4));
        string[] strike = ["handle:Strike:2:arena", "audit:StrikeCommand:Accepted", "after:StrikeCommand:Accepted:1:ComboCommand"];
        Assert.That(Log, Is.EqualTo(strike.Concat(strike)
            .Concat(["handle:Combo:4", "audit:ComboCommand:Accepted", "after:ComboCommand:Accepted:0:none"])));
    }

    [Test]
    public async Task A_send_from_an_After_hook_runs_inline() {
        var result = await Sender.Publish(new StrikeCommand(11), default);

        Assert.That(result.Value, Is.EqualTo(10));
        Assert.That(Log, Is.EqualTo(new[] {
            "handle:Strike:10:arena", "counter",
            "handle:Strike:0:arena", "audit:StrikeCommand:Accepted", "after:StrikeCommand:Accepted:1:StrikeCommand",
            "audit:StrikeCommand:Accepted", "after:StrikeCommand:Accepted:0:none",
        }));
    }

    [Test]
    public void A_fault_runs_the_after_stages_then_throws() {
        var error = Assert.ThrowsAsync<InvalidOperationException>(() => Sender.Publish(new FailCommand(), default));

        Assert.That(error!.Message, Is.EqualTo("The arena failed."));
        Assert.That(Log, Is.EqualTo(new[] { "audit:FailCommand:Faulted", "after:FailCommand:Faulted:0:none" }));
    }

    [Test]
    public async Task A_fault_that_the_runner_catches_gives_a_failed_result() {
        var pipeline = new PipelineBuilder<ArenaMove>().SingleHandler().HandlersOf(typeof(CommandHandler<,>)).Runner<CatchRunner>()
            .Build(scope.ServiceProvider);

        var result = await pipeline.SendAsync<int>(new FailCommand());

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(new Error("Fault", "The arena failed.")));
        Assert.That(result.Envelope?.State, Is.EqualTo(EnvelopeState.Faulted));
    }

    [Test]
    public void A_synchronous_run_completes_at_once() {
        var inline = new PipelineBuilder<ArenaMove>().SingleHandler().HandlersOf(typeof(CommandHandler<,>)).Build(scope.ServiceProvider);

        var sent = inline.SendAsync<int>(new StrikeCommand(3));

        Assert.That(sent.IsCompleted, Is.True);
        Assert.That(sent.Result.Value, Is.EqualTo(2));
    }

    [Test]
    public async Task A_custom_pipeline_with_no_handler_for_the_message_falls_back() {
        using var app = new TestApp(new ArenaModule())
            .With(services => services.AddPipeline(new PipelineBuilder<StrikeCommand>().SingleHandler().EndsRun().HandlersOf(typeof(FinisherHandler<>))))
            .Build();
        await using var appScope = app.Services.CreateAsyncScope();

        var result = await appScope.ServiceProvider.GetRequiredService<IBus>()
            .Publish(new StrikeCommand(5), default);

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(app.Services.GetRequiredService<ArenaLog>().Lines, Does.Contain("audit:StrikeCommand:Accepted"));
    }

    [Test]
    public async Task A_pipeline_runs_the_hooks_of_its_message_type_with_no_hook_base() {
        var pipeline = new PipelineBuilder<ArenaMove>().SingleHandler().HandlersOf(typeof(CommandHandler<,>))
            .Build(scope.ServiceProvider);

        var result = await pipeline.SendAsync<int>(new StrikeCommand(5));

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(Log, Is.EqualTo(new[] { "handle:Strike:4:arena", "audit:StrikeCommand:Accepted", "after:StrikeCommand:Accepted:0:none" }));
    }

    [Test]
    public void A_step_is_added_one_time() {
        var builder = new PipelineBuilder<ArenaMove>().SingleHandler().BeforeStep<TagStep>().AfterStep<AuditStep>();

        var before = Assert.Throws<InvalidOperationException>(() => builder.BeforeStep<TagStep>());
        var after = Assert.Throws<InvalidOperationException>(() => builder.AfterStep<AuditStep>());

        Assert.That(before!.Message, Does.StartWith("Arena.Slices.Duel.TagStep is already a before step"));
        Assert.That(after!.Message, Does.StartWith("Arena.Slices.Duel.AuditStep is already an after step"));
    }

    [Test]
    public async Task Two_kinds_with_one_message_base_have_their_own_pipelines() {
        using var app = new TestApp(new CardsModule(), new ResourcesModule(), new AnswersModule()).Build();
        await using var appScope = app.Services.CreateAsyncScope();

        var answer = await appScope.ServiceProvider.GetRequiredService<IBus>().Publish(new AnswerRequest(null));
        var pay = await appScope.ServiceProvider.GetRequiredService<IBus>()
            .Publish(new PayCostCommand(new Cost(ResourceKeys.Mana.Name, 3)), default);

        Assert.That(answer.Value, Is.EqualTo(new AnswerResponse("done")));
        Assert.That(pay.Value, Is.EqualTo(new PayCostResult(true, 7)));
    }

    [Test]
    public async Task A_pipeline_of_a_derived_handler_base_takes_the_sends_of_its_kind() {
        using var app = FinisherApp();
        await using var appScope = app.Services.CreateAsyncScope();

        var result = await appScope.ServiceProvider.GetRequiredService<IBus>()
            .Publish(new UppercutCommand(), default);

        Assert.That(result.Value, Is.EqualTo(9));
        Assert.That(app.Services.GetRequiredService<ArenaLog>().Lines, Is.EqualTo(new[] { "handle:Uppercut", "audit:UppercutCommand:Accepted", "after:UppercutCommand:Accepted:0:none" }));
    }

    [Test]
    public async Task A_send_with_no_handler_in_the_narrow_pipeline_goes_to_the_wider_pipeline() {
        using var app = FinisherApp();
        await using var appScope = app.Services.CreateAsyncScope();

        var result = await appScope.ServiceProvider.GetRequiredService<IBus>()
            .Publish(new FeintCommand(), default);

        Assert.That(result.Value, Is.EqualTo(1));
        Assert.That(app.Services.GetRequiredService<ArenaLog>().Lines, Is.EqualTo(new[] {
            "handle:Feint", "audit:FeintCommand:Accepted", "after:FeintCommand:Accepted:0:none",
        }));
    }

    [Test]
    public void A_second_pipeline_for_the_same_message_type_fails() {
        var error = Assert.Throws<InvalidOperationException>(() => new TestApp(new ArenaModule())
            .With(services => services.AddPipeline(
                new PipelineBuilder(typeof(ICommand<>)).SingleHandler()))
            .Build());

        Assert.That(error!.Message, Does.Contain("with the same filters"));
    }

    [Test]
    public async Task A_second_command_pipeline_that_takes_each_command_handler_runs_a_command_of_no_nearer_pipeline() {
        using var app = new TestApp(new ArenaModule(), new ResourcesModule())
            .With(services => services.AddPipeline(
                new PipelineBuilder(typeof(ICommand<>)).HandlersOf(typeof(CommandHandler<,>)).BeforeStep<CommandTagStep>()))
            .Build();
        await using var appScope = app.Services.CreateAsyncScope();
        var bus = appScope.ServiceProvider.GetRequiredService<IBus>();

        var change = await bus.Publish(new Resources.Slices.ChangeResource.ChangeResourceCommand(ResourceKeys.Mana, 2), default);
        var feint = await bus.Publish(new FeintCommand(), default);

        Assert.That(change.Value?.Changed, Is.True);
        Assert.That(feint.Value, Is.EqualTo(1));
        Assert.That(app.Services.GetRequiredService<ArenaLog>().Lines, Has.Exactly(1).EqualTo("command:ChangeResourceCommand"));
        Assert.That(app.Services.GetRequiredService<ArenaLog>().Lines, Has.None.EqualTo("command:FeintCommand"));
    }

    [Test]
    public void A_pipeline_rejects_a_message_that_is_not_of_its_base() {
        var pipeline = new PipelineBuilder<ArenaMove>().SingleHandler().HandlersOf(typeof(CommandHandler<,>))
            .Build(scope.ServiceProvider);

        var error = Assert.ThrowsAsync<ArgumentException>(() => pipeline.SendAsync<int>(new AnswerRequest(null)));

        Assert.That(error!.Message, Does.StartWith("Answers.Slices.Answer.AnswerRequest is not a ArenaMove"));
    }

    [Test]
    public void A_message_base_has_one_pipeline_for_each_filter() {
        var services = new ServiceCollection().AddPipeline(new PipelineBuilder(typeof(ArenaCommand<>)).SingleHandler());

        var error = Assert.Throws<InvalidOperationException>(
            () => services.AddPipeline(new PipelineBuilder(typeof(ArenaCommand<>)).AcrossScopes()));

        Assert.That(error!.Message, Does.StartWith("Two pipelines are registered for Arena.Slices.Duel.ArenaCommand`1 with the same filters,"));
    }

    [Test]
    public void A_second_pipeline_of_a_message_base_with_another_filter_is_added() {
        var services = new ServiceCollection().AddPipeline(new PipelineBuilder(typeof(ArenaCommand<>)).SingleHandler());

        Assert.DoesNotThrow(
            () => services.AddPipeline(new PipelineBuilder(typeof(ArenaCommand<>)).Where<IHandler>(typeof(CommandHandler<,>))));
    }

    static TestBuild FinisherApp() => new TestApp(new ArenaModule())
        .With(services => services.AddPipeline(
            new PipelineBuilder<FinisherMove>().SingleHandler().HandlersOf(typeof(FinisherHandler<>))))
        .Build();

    sealed class CatchRunner : IRunner {
        public async Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
            try {
                await run(envelope);
            } catch (InvalidOperationException) {
                return;
            }
        }
    }
}
