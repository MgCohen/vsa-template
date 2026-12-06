namespace ViewLibrary;

using Microsoft.AspNetCore.Components;
using ViewKit.Presenters;

public partial class OpButton {
    [Parameter, EditorRequired] public Op Op { get; set; }
    [Parameter] public Func<Task>? OnClick { get; set; }
    [Parameter] public bool Submit { get; set; }
    [Parameter] public string Variant { get; set; } = "default";
    [Parameter, EditorRequired] public RenderFragment ChildContent { get; set; } = default!;
}
