namespace Umpire.Vsa.Library;

using Microsoft.AspNetCore.Components;
using Umpire.Vsa.Presenters;

public partial class OpError {
    [Parameter, EditorRequired] public Op Op { get; set; }
}
