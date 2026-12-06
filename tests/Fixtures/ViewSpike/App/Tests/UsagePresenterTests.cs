namespace ViewSpike.Tests;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Vsa.Testing.Unit;
using ViewSpike.Features.Usage.Presenters;

public sealed class UsagePresenterTests : VsaUnitTest {
    [Test]
    public async Task The_first_view_loads_the_usage_text_and_percent() {
        using var scope = Provider.CreateScope();
        var usage = scope.ServiceProvider.GetRequiredService<UsagePresenter>();

        await usage.ShowAsync();

        Assert.That(usage.UsedPercent, Is.EqualTo(42));
        Assert.That(usage.UsedText, Is.EqualTo("42 MB of 100 MB"));
    }

    [Test]
    public async Task The_last_change_comes_after_the_loaded_values() {
        using var scope = Provider.CreateScope();
        var usage = scope.ServiceProvider.GetRequiredService<UsagePresenter>();
        var textAtLastChange = "";
        usage.Changed += () => textAtLastChange = usage.UsedText;

        await usage.ShowAsync();

        Assert.That(textAtLastChange, Is.EqualTo("42 MB of 100 MB"));
    }
}
