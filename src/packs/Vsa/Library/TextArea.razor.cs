namespace Umpire.Vsa.Library;

using Microsoft.AspNetCore.Components;

public partial class TextArea {
    [Parameter, EditorRequired] public string Label { get; set; } = "";
    [Parameter] public string Value { get; set; } = "";
    [Parameter] public EventCallback<string> ValueChanged { get; set; }
    [Parameter] public int Rows { get; set; } = 3;

    string InputId => Id("input");

    Task ChangedAsync(ChangeEventArgs change) => ValueChanged.InvokeAsync(change.Value as string ?? "");
}
