namespace Umpire.Vsa.Library;

using Microsoft.AspNetCore.Components;
using Umpire.Vsa.Presenters;

public partial class Tab : IDisposable {
    [CascadingParameter] public Tabs Owner { get; set; } = default!;
    [Parameter, EditorRequired] public string Title { get; set; } = "";
    [Parameter, EditorRequired] public RenderFragment ChildContent { get; set; } = default!;

    internal string TabId => Id("tab");

    internal string PanelId => Id("panel");

    internal string SelectedText => Aria.Of(Selected);

    bool Selected => Owner.Active == this;

    bool Hidden => !Selected;

    public void Dispose() {
        Owner.Remove(this);
        GC.SuppressFinalize(this);
    }

    internal void Select() => Owner.Activate(this);

    protected override void OnInitialized() => Owner.Add(this);
}
