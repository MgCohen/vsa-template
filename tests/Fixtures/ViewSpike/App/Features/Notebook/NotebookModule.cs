namespace ViewSpike.Features.Notebook;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Vsa.Infrastructure;
using ViewSpike.Features.Notebook.Domain;
using ViewSpike.Features.Notebook.Infrastructure;

public sealed class NotebookModule : Module {
    protected override void Configure(IServiceCollection services) {
        services.AddSingleton<NoteStore>();
        services.AddScoped<IRepository<Note, NoteId>, NoteRepository>();
    }
}
