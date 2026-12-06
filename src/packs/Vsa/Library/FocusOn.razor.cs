namespace Umpire.Vsa.Library;

using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

public partial class FocusOn : IAsyncDisposable {
    const string ModulePath = "./_content/Umpire.Web.Library/focus.js";

    ElementReference box;
    IJSObjectReference? module;

    [Parameter, EditorRequired] public RenderFragment ChildContent { get; set; } = default!;

    [Inject] IJSRuntime Js { get; set; } = default!;

    public async ValueTask DisposeAsync() {
        GC.SuppressFinalize(this);
        if (module is null) {
            return;
        }
        var loaded = module;
        module = null;
        try {
            await loaded.DisposeAsync();
        } catch (JSDisconnectedException) {
            return;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender) {
        if (!firstRender) {
            return;
        }
        module = await Js.InvokeAsync<IJSObjectReference>("import", ModulePath);
        await module.InvokeVoidAsync("focusFirst", box);
    }
}
