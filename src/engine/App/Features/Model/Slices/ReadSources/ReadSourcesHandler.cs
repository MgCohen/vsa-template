namespace Model.Slices.ReadSources;

using Facts.Domain.Shared;
using Operations.Infrastructure;
using Umpire.Architecture;
using Umpire.CheckModel;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

sealed class ReadSourcesHandler(RunOptions options) : CommandHandler<ReadSourcesCommand, SourceIndex> {
    public override Task<Result<SourceIndex>> HandleAsync(IEnvelope<ReadSourcesCommand> envelope) =>
        Task.FromResult<Result<SourceIndex>>(new SourceIndex(Of(StateFiles.Of(envelope.Message.Folder, options.State))));

    public static IReadOnlyDictionary<string, ProjectSources> Of(StateFiles? state) {
        var found = new Dictionary<string, ProjectSources>(StringComparer.OrdinalIgnoreCase);
        if (state is null) {
            return found;
        }
        foreach (var project in state.Facts.GroupBy(s => s.ProjectFacts.Project, StringComparer.OrdinalIgnoreCase)) {
            var files = project.OrderByDescending(s => s.ProjectFacts.Written)
                .SelectMany(s => s.ProjectFacts.Files.Where(f => !f.IsGenerated).Select(f => new SourceFile(s.Loaded.FileOf(f), f)))
                .ToList();
            found[project.Key] = new ProjectSources(
                [.. files.Select(f => f.Path).Distinct(StringComparer.OrdinalIgnoreCase)],
                [.. files.SelectMany(f => f.Facts.Types.Select(t => new TypeSource(t.Name.FullName, new Source(f.Path, Math.Max(t.Location.Line, 1)))))
                    .GroupBy(t => t.FullName, StringComparer.Ordinal).Select(g => g.First())]) {
                ProjectFile = project.OrderByDescending(s => s.ProjectFacts.Written)
                    .Select(s => s.ProjectFacts.ProjectFile).FirstOrDefault(f => f is { Length: > 0 }) is { } file ? state.FullPath(file) : null,
            };
        }
        return found;
    }

    sealed record SourceFile(string Path, FileFacts Facts);
}
