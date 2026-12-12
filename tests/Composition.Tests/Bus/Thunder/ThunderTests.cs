namespace Composition.Tests.Bus.Thunder;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;

public sealed class ThunderTests {
    [Test]
    public async Task An_after_hook_of_an_event_runs_around_each_of_its_3_handlers_and_around_each_presenter() {
        using var app = new TestApp(new ThunderModule()).Build();
        await using var scope = app.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new Thundered());

        Assert.That(app.Services.GetRequiredService<ThunderLog>().Lines, Is.EqualTo(new[] {
            "first", "after", "second", "after", "third", "after", "after", "after", "presenter", "after" }));
    }
}
