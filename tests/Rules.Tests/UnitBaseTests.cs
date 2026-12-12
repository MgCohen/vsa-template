namespace Rules.Tests;

using Good;
using Good.Slices.GetItem;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;
using Umpire.Vsa.Testing.Unit;

public sealed class UnitBaseTests : VsaUnitTest {
    protected override IModuleProvider Modules => new FixedModules(new GoodModule());

    [Test]
    public async Task Handle_runs_the_handler_of_the_request() {
        var id = Guid.NewGuid();
        var result = await Handle(new GetItemRequest(id));
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(new GetItemResponse(id)));
    }

    [Test]
    public void Each_test_gets_new_default_fakes() => Assert.That(Events.Published, Is.Empty);

    [Test]
    public async Task A_service_added_after_Handle_fails() {
        await Handle(new GetItemRequest(Guid.NewGuid()));
        Assert.Throws<InvalidOperationException>(() => Mock<IClock>());
    }
}

public sealed class UnitBaseConfigureTests : VsaUnitTest {
    IClock clock = null!;
    IBus bus = null!;

    protected override IModuleProvider Modules => new FixedModules(new GoodModule());

    protected override void Configure(IServiceCollection services) {
        clock = Mock<IClock>();
        clock.Now.Returns(42);
        bus = Mock<IBus>();
    }

    [Test]
    public void The_services_give_the_mock() {
        Assert.That(Provider.GetRequiredService<IClock>().Now, Is.EqualTo(42));
        clock.Now.Returns(7);
    }

    [Test]
    public void Each_test_gets_a_new_mock() => Assert.That(clock.Now, Is.EqualTo(42));

    [Test]
    public void A_mock_replaces_a_default_fake() =>
        Assert.That(Provider.GetRequiredService<IBus>(), Is.SameAs(bus));
}

public interface IClock {
    int Now { get; }
}

public sealed class UnitBaseEventTests : VsaUnitTest {
    protected override IModuleProvider Modules => new FixedModules(new Lamp.LampModule());

    [Test]
    public async Task An_event_with_a_handler_and_a_presenter_runs_in_two_pipelines_and_is_recorded_one_time() {
        using var scope = Provider.CreateScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Lamp.Dimmed("blue"));

        Assert.That(Provider.GetRequiredService<Lamp.LampLog>().Lines,
            Is.EqualTo(new[] { "handler:blue", "after:blue", "after:blue", "presenter:blue" }));
        Assert.That(Events.Published, Has.Count.EqualTo(1));
    }
}

public sealed class UnitBaseAcrossScopesTests : VsaUnitTest {
    protected override IModuleProvider Modules => new FixedModules(new Lamp.LampModule(), new DimmedAcrossScopesModule());

    [Test]
    public async Task A_narrow_catch_pipeline_across_scopes_records_the_event_one_time() {
        using var first = Provider.CreateScope();
        using var second = Provider.CreateScope();
        using var joinedFirst = first.ServiceProvider.JoinRouter();
        using var joinedSecond = second.ServiceProvider.JoinRouter();

        await first.ServiceProvider.GetRequiredService<IBus>().Publish(new Lamp.Dimmed("blue"));
        await Task.Delay(200);

        Assert.That(Events.Published, Has.Count.EqualTo(1));
    }
}

public sealed class DimmedAcrossScopesModule : Module {
    protected override void Configure(IServiceCollection services) =>
        services.AddPipeline(new PipelineBuilder<Lamp.Dimmed>().AcrossScopes());
}

public sealed class UnitBasePresenterTests : VsaUnitTest {
    protected override IModuleProvider Modules => new FixedModules(new Glow.GlowModule());

    [Test]
    public async Task An_event_that_only_a_presenter_handles_runs_the_presenter_and_is_recorded() {
        using var scope = Provider.CreateScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Glow.Glowed());

        Assert.That(Provider.GetRequiredService<Glow.GlowLog>().Lines, Is.EqualTo(new[] { "presenter" }));
        Assert.That(Events.Published, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task An_event_with_a_handler_and_a_presenter_runs_both_because_no_hold_stops_them() {
        using var scope = Provider.CreateScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Glow.Flared());

        Assert.That(Provider.GetRequiredService<Glow.GlowLog>().Lines, Is.EqualTo(new[] { "handler", "presenter" }));
    }
}
