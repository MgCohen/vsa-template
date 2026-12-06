namespace Umpire.Vsa.Library;

using Microsoft.AspNetCore.Components;

public partial class IconLink {
    [Parameter, EditorRequired] public string Href { get; set; } = "";
    [Parameter, EditorRequired] public Icon Icon { get; set; } = default!;
    [Parameter, EditorRequired] public string Label { get; set; } = "";
}
