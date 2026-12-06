namespace Umpire.Vsa.Views;

using Microsoft.AspNetCore.Components;
using Umpire.Vsa.Presenters;

public abstract class PresenterComponent<T> : PresenterWatcher where T : Presenter {
    [Inject] protected T Presenter { get; set; } = default!;

    private protected sealed override void Initialized() => Watch(Presenter);
}
