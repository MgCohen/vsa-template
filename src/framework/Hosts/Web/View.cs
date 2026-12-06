namespace Umpire.Hosts.Web;

using Microsoft.AspNetCore.Components;

public abstract class View : ComponentBase {
    public sealed override Task SetParametersAsync(ParameterView parameters) => base.SetParametersAsync(parameters);

    protected sealed override void OnInitialized() => Initialized();

    protected sealed override Task OnInitializedAsync() => Task.CompletedTask;

    protected sealed override void OnParametersSet() => ParametersSet();

    protected sealed override Task OnParametersSetAsync() => Task.CompletedTask;

    protected sealed override void OnAfterRender(bool firstRender) { }

    protected sealed override Task OnAfterRenderAsync(bool firstRender) =>
        firstRender ? FirstRenderedAsync() : Task.CompletedTask;

    protected sealed override bool ShouldRender() => true;

    private protected virtual void Initialized() { }

    private protected virtual void ParametersSet() { }

    private protected virtual Task FirstRenderedAsync() => Task.CompletedTask;
}
