namespace Umpire.CheckModel;

static class FactsReader {
    public static ProjectFacts Read(FactsDocument document) {
        var types = document.Types ?? [];
        var placed = types.Where(t => t.Local).SelectMany(t => t.Paths).Distinct(StringComparer.Ordinal).Select(path => new FileFacts(path, false));
        var empty = (document.FilesWithNoType ?? []).Select(path => new FileFacts(path, false, HasType: false));
        return ProjectFacts.Of(document.Id.Project, placed.Concat(empty), types) with {
            References = [.. types.Where(t => !t.Local).Select(t => t.Ref.Assembly).Concat(document.References ?? [])
                .Distinct(StringComparer.Ordinal)
                .OrderBy(a => a, StringComparer.Ordinal).Select(a => new ProjectReference(a))],
            NotCompiled = document.NotCompiled ?? [],
            ProjectFile = document.ProjectFile,
            Target = document.Id.Target,
            ReferenceOnly = document.References ?? [],
        };
    }
}
