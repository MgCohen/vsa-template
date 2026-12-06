namespace ViewKit.Views;

using Microsoft.AspNetCore.Components;
using ViewKit.Presenters;

public abstract class PresenterPage<T> : PresenterWatcher where T : Presenter {
    [Inject] public T Presenter { get; set; } = default!;

    private protected sealed override void Initialized() => Watch(Presenter);
}
