namespace Umpire.Vsa.Library;

using Microsoft.AspNetCore.Components;
using Umpire.Vsa.Presenters;

public partial class Select {
    [Parameter, EditorRequired] public string Label { get; set; } = "";
    [Parameter, EditorRequired] public IReadOnlyList<Choice> Options { get; set; } = [];
    [Parameter] public string Value { get; set; } = "";
    [Parameter] public EventCallback<string> ValueChanged { get; set; }

    string InputId => Id("input");

    Task ChangedAsync(ChangeEventArgs change) => ValueChanged.InvokeAsync(change.Value as string ?? "");
}
