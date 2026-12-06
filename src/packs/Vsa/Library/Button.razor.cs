namespace Umpire.Vsa.Library;

using Microsoft.AspNetCore.Components;
using Umpire.Vsa.Presenters;

public partial class Button {
    [Parameter] public bool Submit { get; set; }
    [Parameter] public bool Busy { get; set; }
    [Parameter] public string Variant { get; set; } = "default";
    [Parameter] public Func<Task>? OnClick { get; set; }
    [Parameter, EditorRequired] public RenderFragment ChildContent { get; set; } = default!;

    string Type => Submit ? "submit" : "button";

    string BusyText => Aria.Of(Busy);

    Task ClickAsync() => Submit || Busy || OnClick is null ? Task.CompletedTask : OnClick();
}
