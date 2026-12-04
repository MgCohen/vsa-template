namespace Model.Slices.ReadSources;

using Facts.Domain.Shared;
using Umpire.Vsa.Contracts.Commands;

public sealed record ReadSourcesCommand(string Folder) : ICommand<SourceIndex>;
