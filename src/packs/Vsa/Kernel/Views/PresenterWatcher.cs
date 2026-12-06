namespace Umpire.Vsa.Views;

using Umpire.Hosts.Web;
using Umpire.Vsa.Presenters;

public abstract class PresenterWatcher : View, IDisposable {
    Presenter[] watched = [];
    bool shown;
    bool disposed;

    public void Dispose() {
        if (disposed) {
            return;
        }
        disposed = true;
        Unwatch();
        GC.SuppressFinalize(this);
    }

    protected void Watch(params Presenter[] presenters) {
        if (Enumerable.SequenceEqual(watched, presenters, ReferenceEqualityComparer.Instance)) {
            return;
        }
        Unwatch();
        watched = [.. presenters];
        foreach (var presenter in watched) {
            presenter.Changed += OnChanged;
        }
        if (shown) {
            ShowLater(watched);
        }
    }

    private protected override Task FirstRenderedAsync() {
        shown = true;
        return ShowAsync(watched);
    }

    static async Task ShowAsync(Presenter[] presenters) {
        foreach (var presenter in presenters) {
            await presenter.ShowAsync();
        }
    }

    async void ShowLater(Presenter[] presenters) {
        try {
            await ShowAsync(presenters);
        } catch (Exception e) {
            await DispatchExceptionAsync(e);
        }
    }

    async void OnChanged() {
        if (disposed) {
            return;
        }
        try {
            await InvokeAsync(StateHasChanged);
        } catch (Exception e) {
            await DispatchExceptionAsync(e);
        }
    }

    void Unwatch() {
        foreach (var presenter in watched) {
            presenter.Changed -= OnChanged;
            if (shown) {
                presenter.Hide();
            }
        }
        watched = [];
    }
}
