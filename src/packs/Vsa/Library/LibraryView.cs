namespace Umpire.Vsa.Library;

using System.Globalization;
using Microsoft.AspNetCore.Components;

public abstract class LibraryView : ComponentBase {
    static int instances;
    readonly string prefix = "v" + Interlocked.Increment(ref instances).ToString(CultureInfo.InvariantCulture);

    protected string Id(string name) => $"{prefix}-{name}";
}
