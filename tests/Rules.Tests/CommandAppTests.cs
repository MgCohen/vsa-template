namespace Rules.Tests;

using Cards;
using Cards.Domain.Shared;
using Cards.Slices.PayCost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Resources;
using Resources.Domain.Shared;
using Resources.Slices.ChangeResource;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Testing.Unit;

public sealed class UnitBaseCommandTests : VsaUnitTest {
    IBus bus = null!;

    protected override IModuleProvider Modules => new FixedModules(new CardsModule(), new ResourcesModule());

    protected override void Configure(IServiceCollection services) {
        bus = Mock<IBus>();
        bus.Publish(Arg.Any<ChangeResourceCommand>(), Arg.Any<CancellationToken>()).Returns(new ChangeResourceResult(true, 7));
    }

    [Test]
    public async Task Send_runs_the_handler_of_the_command() {
        var cost = new Cost(ResourceKeys.Mana.Name, 3);

        var result = await Send(new PayCostCommand(cost));

        Assert.That(result.Value, Is.EqualTo(new PayCostResult(true, 7)));
        await bus.Received(1).Publish(new ChangeResourceCommand(ResourceKeys.Mana, -3), Arg.Any<CancellationToken>());
        await bus.Received(1).Publish(Arg.Is<CostPaid>(paid => paid.Cost == cost), Arg.Any<CancellationToken>());
    }
}

public sealed class UnitBaseHookTests : VsaUnitTest {
    protected override IModuleProvider Modules => new FixedModules(new Arena.ArenaModule());

    [Test]
    public async Task Send_runs_the_hooks_of_its_command_around_the_listed_handler() {
        var result = await Send(new Arena.Slices.Duel.StrikeCommand(5));

        Assert.That(result.Value, Is.EqualTo(4));
    }
}

public sealed class UnitBaseValidatorTests : VsaUnitTest {
    protected override IModuleProvider Modules => new FixedModules(new Arena.ArenaModule());

    [Test]
    public async Task Send_gives_the_reject_of_a_validator_of_its_command() {
        var result = await Send(new Arena.Slices.Duel.StrikeCommand(-1));

        Assert.That(result.Error?.Code, Is.EqualTo("arena.negative"));
    }
}
