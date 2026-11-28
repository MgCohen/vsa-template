namespace SessionNotes.Plugins.Sessions.Views;

using Microsoft.AspNetCore.Components;
using SessionNotes.Plugins.Sessions.Infrastructure;

public abstract class SessionView : ComponentBase, IDisposable {
    [Inject] protected Session Session { get; set; } = default!;

    protected override void OnInitialized() {
        Session.UseDispatcher(work => InvokeAsync(work));
        Session.Delivered += Render;
    }

    protected void Render() => StateHasChanged();

    public void Dispose() {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing) {
        if (disposing) {
            Session.Delivered -= Render;
        }
    }
}
