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
    protected override IModuleProvider Modules => new FixedModules(new GoodModule(), new PingModule());

    [Test]
    public async Task An_event_that_runs_in_two_pipelines_is_recorded_one_time() {
        Events.RunHandlers = true;
        using var scope = Provider.CreateScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Pinged());

        Assert.That(Events.Published, Has.Count.EqualTo(1));
    }
}

public sealed record Pinged : IntegrationEvent;

public sealed class PingModule : Module {
    protected override void Configure(IServiceCollection services) =>
        services.AddPipeline(new PipelineBuilder<Pinged>());
}

public sealed class UnitBasePresenterTests : VsaUnitTest {
    protected override IModuleProvider Modules => new FixedModules(new Glow.GlowModule());

    [Test]
    public async Task An_event_that_only_a_presenter_handles_is_held_when_the_handlers_do_not_run() {
        using var scope = Provider.CreateScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Glow.Glowed());

        Assert.That(Provider.GetRequiredService<Glow.GlowLog>().Lines, Is.Empty);
        Assert.That(Events.Published, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task An_end_of_the_run_in_the_event_pipeline_also_stops_the_presenter_pipeline() {
        using var scope = Provider.CreateScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Glow.Flared());

        Assert.That(Provider.GetRequiredService<Glow.GlowLog>().Lines, Is.Empty);
    }
}
