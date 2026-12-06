namespace Umpire.Vsa.Library;

using Microsoft.AspNetCore.Components;

public partial class Checkbox {
    [Parameter, EditorRequired] public string Label { get; set; } = "";
    [Parameter] public bool Value { get; set; }
    [Parameter] public EventCallback<bool> ValueChanged { get; set; }

    Task ChangedAsync(ChangeEventArgs change) => ValueChanged.InvokeAsync(change.Value is true);
}
