namespace Umpire.Vsa.Library;

using Microsoft.AspNetCore.Components;
using Umpire.Vsa.Presenters;

public partial class OpButton {
    [Parameter, EditorRequired] public Op Op { get; set; }
    [Parameter] public Func<Task>? OnClick { get; set; }
    [Parameter] public bool Submit { get; set; }
    [Parameter] public string Variant { get; set; } = "default";
    [Parameter, EditorRequired] public RenderFragment ChildContent { get; set; } = default!;
}
