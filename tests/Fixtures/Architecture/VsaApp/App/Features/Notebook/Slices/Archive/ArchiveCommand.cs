namespace VsaApp.Features.Notebook.Slices.Archive;

using Umpire.Vsa.Commands;

public sealed record ArchiveCommand(string Title) : ICommand<ArchiveResult>;
