namespace VsaApp.Features.Notebook.Slices.Archive;

using Umpire.Messages.Contracts;

public sealed record ArchiveCommand(string Title) : ICommand<ArchiveResult>;
