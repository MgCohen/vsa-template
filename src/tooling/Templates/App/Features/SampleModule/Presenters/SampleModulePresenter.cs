namespace SampleApp.Features.SampleModule.Presenters;

using SampleApp.Features.SampleModule.Slices.GetStatus;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Presenters;

public sealed class SampleModulePresenter(IBus bus) : Presenter(bus) {
    public string Status { get; private set; } = "";

    public Op Load => OpOf(nameof(LoadAsync));

    public Task LoadAsync() => Run(new GetStatusRequest(), status => Status = status.Status);

    protected override Task OnShownAsync() => LoadAsync();
}
