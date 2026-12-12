namespace Model.Slices.ReadSources;

using Facts.Domain.Shared;
using Umpire.Messages.Contracts;

public sealed record ReadSourcesCommand(string Folder) : ICommand<SourceIndex>;
