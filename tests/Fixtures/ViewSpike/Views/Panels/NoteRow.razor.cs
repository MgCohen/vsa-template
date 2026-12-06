namespace ViewSpike.Views.Panels;

using Microsoft.AspNetCore.Components;
using ViewSpike.Features.Notebook.Presenters;

public partial class NoteRow {
    [Parameter, EditorRequired] public NoteItem Note { get; set; } = default!;
}
