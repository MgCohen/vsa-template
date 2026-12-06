namespace Umpire.Vsa.Library;

using System.Globalization;
using Microsoft.AspNetCore.Components;

public partial class UsageBar {
    [Parameter, EditorRequired] public string Label { get; set; } = "";
    [Parameter, EditorRequired] public int Value { get; set; }

    int Shown => Math.Clamp(Value, 0, 100);

    string ValueText => string.Create(CultureInfo.InvariantCulture, $"{Shown} percent");
}
