namespace ViewKit.Views;

using Microsoft.AspNetCore.Components;
using ViewKit.Presenters;

public abstract class PresenterComponent<T> : PresenterWatcher where T : Presenter {
    [Parameter, EditorRequired] public T Presenter { get; set; } = default!;

    private protected sealed override void ParametersSet() => Watch(Presenter);
}
