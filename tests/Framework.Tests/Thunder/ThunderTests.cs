namespace Framework.Tests.Thunder;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Events;
using Umpire.Vsa.Presenters;

public sealed class ThunderTests {
    [Test]
    public async Task An_after_hook_of_an_event_runs_around_each_of_its_3_handlers_and_around_the_presenter() {
        var types = new AppTypes(new FixedModules(new ThunderModule()));
        var services = new ServiceCollection().AddSingleton(types).AddSingleton<ThunderLog>();
        services.AddEventHandlers(typeof(Presenter));
        services.AddPresenters(types);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Thundered());

        Assert.That(provider.GetRequiredService<ThunderLog>().Lines, Is.EqualTo(new[] {
            "first", "after", "second", "after", "third", "after", "presenter", "after" }));
    }

    public sealed class ThunderModule : Module;
}
