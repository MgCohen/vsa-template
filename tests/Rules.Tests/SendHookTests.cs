namespace Rules.Tests;

using Microsoft.Extensions.DependencyInjection;
using Rules.Tests.Pay;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Testing.Unit;

public sealed class SendHookTests : VsaUnitTest {
    protected override IModuleProvider Modules => new FixedModules(new PayModule());

    [Test]
    public async Task F7_a_test_send_runs_the_validators_and_the_hooks_of_its_command_around_the_handler() {
        var result = await Send(new PayCommand(2));

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(Provider.GetRequiredService<PayLog>().Lines, Is.EqualTo(new[] { "validate", "before", "pay:respond", "after" }));
    }

    [Test]
    public async Task F7_a_test_send_gives_the_reject_of_a_validator_to_the_caller_and_the_after_hook_and_runs_no_handler() {
        var result = await Send(new PayCommand(0));

        Assert.That(result.Error, Is.EqualTo(new Error("pay.gold", "Pay one gold or more.")));
        Assert.That(Provider.GetRequiredService<PayLog>().Lines, Is.EqualTo(new[] { "validate", "after" }));
    }
}
