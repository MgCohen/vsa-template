namespace ViewSpike.Tests;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Vsa.Testing.Unit;
using Umpire.Vsa.Presenters;
using ViewSpike.Features.Settings.Presenters;

public sealed class SettingsPresenterTests : VsaUnitTest {
    static readonly string[] allThemes = ["system", "light", "dark"];
    static readonly string[] notesOnly = ["/notes"];

    [Test]
    public async Task The_first_view_loads_the_settings_and_the_theme_choices() {
        using var scope = Provider.CreateScope();
        var settings = scope.ServiceProvider.GetRequiredService<SettingsPresenter>();

        await settings.ShowAsync();

        Assert.That(settings.Draft.Theme, Is.EqualTo("system"));
        Assert.That(settings.Themes.Select(t => t.Value), Is.EqualTo(allThemes));
    }

    [Test]
    public async Task A_save_goes_to_the_notes() {
        using var scope = Provider.CreateScope();
        var settings = scope.ServiceProvider.GetRequiredService<SettingsPresenter>();
        var navigator = (RecordingNavigator)scope.ServiceProvider.GetRequiredService<INavigator>();
        await settings.ShowAsync();
        settings.Draft.Theme = "dark";

        await settings.SaveAsync();

        Assert.That(navigator.Paths, Is.EqualTo(notesOnly));
    }

    [Test]
    public async Task An_unknown_theme_gives_an_error_and_stays_on_the_page() {
        using var scope = Provider.CreateScope();
        var settings = scope.ServiceProvider.GetRequiredService<SettingsPresenter>();
        var navigator = (RecordingNavigator)scope.ServiceProvider.GetRequiredService<INavigator>();
        settings.Draft.Theme = "pink";

        await settings.SaveAsync();

        Assert.That(settings.Save.Failed, Is.True);
        Assert.That(navigator.Paths, Is.Empty);
    }

    protected override void Configure(IServiceCollection services) =>
        services.AddScoped<INavigator, RecordingNavigator>();
}
