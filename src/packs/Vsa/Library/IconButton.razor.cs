namespace Umpire.Vsa.Library;

using Microsoft.AspNetCore.Components;
using Umpire.Vsa.Presenters;

public partial class IconButton {
    [Parameter, EditorRequired] public Icon Icon { get; set; } = default!;
    [Parameter, EditorRequired] public string Label { get; set; } = "";
    [Parameter, EditorRequired] public Func<Task> OnClick { get; set; } = default!;
    [Parameter] public Op Op { get; set; }

    string BusyText => Aria.Of(Op.Busy);

    Task ClickAsync() => Op.Busy ? Task.CompletedTask : OnClick();
}
