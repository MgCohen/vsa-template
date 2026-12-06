namespace ViewSpike.Features.Settings.Presenters;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Presenters;
using ViewSpike.Features.Settings.Slices.GetSettings;
using ViewSpike.Features.Settings.Slices.SaveSettings;

public sealed class SettingsPresenter(IBus bus, INavigator navigator) : Presenter(bus) {
    const string NotesPath = "/notes";

    public SettingsDraft Draft { get; private set; } = new();
    public IReadOnlyList<Choice> Themes { get; private set; } = [];
    public Op Load => OpOf(nameof(LoadAsync));
    public Op Save => OpOf(nameof(SaveAsync));

    public Task SaveAsync() =>
        Run(new SaveSettingsRequest(Draft.Theme, Draft.Compact, Draft.Signature), _ => navigator.GoTo(NotesPath));

    protected override Task OnShownAsync() => LoadAsync();

    static string ThemeText(string theme) => theme switch {
        "light" => "Light",
        "dark" => "Dark",
        _ => "Same as the system",
    };

    Task LoadAsync() => Run(new GetSettingsRequest(), Apply);

    void Apply(GetSettingsResponse settings) {
        Draft = new SettingsDraft {
            Theme = settings.Theme,
            Compact = settings.Compact,
            Signature = settings.Signature,
        };
        Themes = [.. settings.Themes.Select(theme => new Choice(theme, ThemeText(theme)))];
    }
}
