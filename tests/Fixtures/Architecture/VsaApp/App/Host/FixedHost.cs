namespace VsaApp.Host;

using Umpire.Kernels;
using VsaApp.Features.Notebook;

public sealed class FixedHost : AppHost {
    public static FixedModules Modules() => new(new NotebookModule());
}
