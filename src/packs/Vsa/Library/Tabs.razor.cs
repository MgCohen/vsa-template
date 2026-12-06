namespace Umpire.Vsa.Library;

using Microsoft.AspNetCore.Components;

public partial class Tabs {
    readonly List<Tab> items = [];

    [Parameter, EditorRequired] public RenderFragment ChildContent { get; set; } = default!;

    internal Tab? Active { get; private set; }

    IReadOnlyList<Tab> Items => items;

    internal void Add(Tab tab) {
        items.Add(tab);
        Active ??= tab;
        StateHasChanged();
    }

    internal void Remove(Tab tab) {
        items.Remove(tab);
        if (Active == tab) {
            Active = items.FirstOrDefault();
        }
        StateHasChanged();
    }

    internal void Activate(Tab tab) {
        Active = tab;
        StateHasChanged();
    }
}
