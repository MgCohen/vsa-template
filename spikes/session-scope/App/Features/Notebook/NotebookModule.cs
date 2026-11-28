namespace SessionNotes.Features.Notebook;

using Microsoft.Extensions.DependencyInjection;
using SessionNotes.Features.Notebook.Infrastructure;
using Umpire.Kernels;

public sealed class NotebookModule : Module {
    protected override void Configure(IServiceCollection services) {
        services.AddSingleton<NoteStore>();
    }
}
