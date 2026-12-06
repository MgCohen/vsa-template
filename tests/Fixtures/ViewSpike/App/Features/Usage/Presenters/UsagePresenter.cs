namespace ViewSpike.Features.Usage.Presenters;

using System.Globalization;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Presenters;
using ViewSpike.Features.Usage.Slices.GetUsage;

public sealed class UsagePresenter(IBus bus) : Presenter(bus) {
    public int UsedPercent { get; private set; }
    public string UsedText { get; private set; } = "";
    public Op Load => OpOf(nameof(LoadAsync));

    protected override Task OnShownAsync() => LoadAsync();

    Task LoadAsync() => Run(new GetUsageRequest(), Apply);

    void Apply(GetUsageResponse usage) {
        UsedPercent = usage.QuotaMegabytes == 0 ? 0 : usage.UsedMegabytes * 100 / usage.QuotaMegabytes;
        UsedText = string.Create(
            CultureInfo.InvariantCulture, $"{usage.UsedMegabytes} MB of {usage.QuotaMegabytes} MB");
    }
}
