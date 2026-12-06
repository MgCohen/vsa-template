namespace Umpire.Vsa.Library;

using Microsoft.AspNetCore.Components;
using Umpire.Vsa.Presenters;

public partial class TextField {
    [Parameter, EditorRequired] public string Label { get; set; } = "";
    [Parameter] public string Value { get; set; } = "";
    [Parameter] public EventCallback<string> ValueChanged { get; set; }
    [Parameter] public string? Placeholder { get; set; }
    [Parameter] public string? Error { get; set; }

    string InputId => Id("input");

    string ErrorId => Id("error");

    bool HasError => Error is not null;

    string InvalidText => Aria.Of(HasError);

    string? DescribedBy => HasError ? ErrorId : null;

    Task ChangedAsync(ChangeEventArgs change) => ValueChanged.InvokeAsync(change.Value as string ?? "");
}
