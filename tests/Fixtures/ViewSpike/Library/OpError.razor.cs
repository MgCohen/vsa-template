namespace ViewLibrary;

using Microsoft.AspNetCore.Components;
using ViewKit.Presenters;

public partial class OpError {
    [Parameter, EditorRequired] public Op Op { get; set; }
}
