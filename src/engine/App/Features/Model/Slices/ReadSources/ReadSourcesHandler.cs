namespace Model.Slices.ReadSources;

using Facts.Domain.Shared;
using Operations.Infrastructure;
using Umpire.Architecture;
using Umpire.CheckModel;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

sealed class ReadSourcesHandler(RunOptions options) : CommandHandler<ReadSourcesCommand, SourceIndex> {
    public override Task<Result<SourceIndex>> HandleAsync(IEnvelope<ReadSourcesCommand> envelope) {
        var folder = envelope.Message.Folder;
        return Task.FromResult<Result<SourceIndex>>(new SourceIndex(Of(StateFiles.Of(folder, options.StateOf(folder)))));
    }

    public static IReadOnlyDictionary<string, ProjectSources> Of(StateFiles? state) {
        var found = new Dictionary<string, ProjectSources>(StringComparer.OrdinalIgnoreCase);
        if (state is null) {
            return found;
        }
        foreach (var project in state.Facts.GroupBy(s => s.ProjectFacts.Project, StringComparer.OrdinalIgnoreCase)) {
            var newest = project.OrderByDescending(s => s.ProjectFacts.Written).ToList();
            var files = newest
                .SelectMany(s => s.ProjectFacts.Files.Where(f => !f.IsGenerated).Select(f => new SourceFile(s.Loaded.FileOf(f), f)))
                .ToList();
            var projectFile = newest.Select(s => s.ProjectFacts.ProjectFile).FirstOrDefault(f => f is { Length: > 0 });
            found[project.Key] = new ProjectSources(
                [.. files.Select(f => f.Path).Distinct(StringComparer.OrdinalIgnoreCase)],
                [.. files.SelectMany(f => f.Facts.Types.Select(t => Source(t, f.Path)))
                    .GroupBy(t => t.FullName, StringComparer.Ordinal).Select(g => g.First())]) {
                ProjectFile = projectFile is null ? null : state.FullPath(projectFile),
            };
        }
        return found;
    }

    static TypeSource Source(Umpire.CheckModel.TypeFacts type, string file) =>
        new(type.Name.FullName, new Source(file, Math.Max(type.Location.Line, 1)));

    sealed record SourceFile(string Path, FileFacts Facts);
}
