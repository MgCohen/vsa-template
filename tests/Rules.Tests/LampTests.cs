namespace Rules.Tests;

using Microsoft.Extensions.DependencyInjection;
using Rules.Tests.Lamp;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Vsa;
using Umpire.Vsa.Events;
using Umpire.Vsa.Testing.Unit;

public sealed class LampUnitTests : VsaUnitTest {
    protected override IModuleProvider Modules => new FixedModules(new LampModule());

    LampLog Log => Provider.GetRequiredService<LampLog>();

    [Test]
    public async Task In_a_unit_test_an_event_with_no_handler_gives_success_and_is_recorded() {
        var result = await Publish(new Dark());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(Events.Published, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task In_a_unit_test_an_event_with_only_a_presenter_runs_its_validator_and_a_reject_stops_the_presenter() {
        var result = await Publish(new Lit("off"));

        Assert.That(result.Error?.Code, Is.EqualTo(LitValidator.Off));
        Assert.That(Log.Lines, Is.EqualTo(new[] { "validate:off" }));
        Assert.That(Events.Published, Is.Empty);
    }

    [Test]
    public async Task In_a_unit_test_an_each_handler_hook_runs_around_RecordEvents_and_the_record_holds_the_changed_message() {
        var result = await Publish(new Lit("red"));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(Log.Lines, Is.EqualTo(new[] { "validate:red", "upper:red", "presenter:RED" }));
        Assert.That(Events.OfType<Lit>().Select(lit => lit.Color), Is.EqualTo(new[] { "RED" }));
    }

    async Task<Result> Publish(IntegrationEvent published) {
        using var scope = Provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IBus>().Publish(published);
    }
}

public sealed class LampAppTests {
    [Test]
    public async Task In_the_app_an_event_with_no_handler_gives_the_no_handler_error() {
        var app = LampApp.Started();
        try {
            var result = await app.Publish(new Dark());

            Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
        } finally {
            app.Stop();
        }
    }

    [Test]
    public async Task In_the_app_an_event_with_only_a_presenter_runs_no_event_validator_and_no_event_hook() {
        var app = LampApp.Started();
        try {
            var result = await app.Publish(new Lit("off"));

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(app.Log.Lines, Is.EqualTo(new[] { "presenter:off" }));
        } finally {
            app.Stop();
        }
    }

    [Test]
    public async Task In_the_app_an_event_with_a_handler_and_a_presenter_runs_its_hooks_one_time() {
        var app = LampApp.Started();
        try {
            var result = await app.Publish(new Dimmed("blue"));

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(app.Log.Lines, Is.EqualTo(new[] { "handler:blue", "after:blue", "presenter:blue" }));
        } finally {
            app.Stop();
        }
    }

    sealed class LampApp : App<VsaKernel> {
        public LampLog Log => Provider.GetRequiredService<LampLog>();

        IServiceProvider Provider => Services ?? throw new InvalidOperationException("The app does not run.");

        public static LampApp Started() =>
            AppBuilder<LampApp>.WithHost(new AppHost()).WithModules(new FixedModules(new LampModule())).Run();

        public async Task<Result> Publish(IntegrationEvent published) {
            using var scope = Provider.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<IBus>().Publish(published);
        }

        public void Stop() => Stop(0);
    }
}
