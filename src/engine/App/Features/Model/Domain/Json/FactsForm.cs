namespace Umpire.CheckModel;

using Umpire.Architecture;

public static class FactsForm {
    public static StoredFacts Stored(FactsDocument document) {
        var project = document.Id.Project;
        return new StoredFacts(
            document.Version, document.Id, document.ProjectFile,
            Listed(document.NotCompiled), Listed(document.FilesWithNoType),
            [.. (document.Types ?? []).Select(type => Stored(type, project))]);
    }

    public static FactsDocument Document(StoredFacts stored) {
        var project = stored.Id.Project;
        return new FactsDocument(
            stored.Id, stored.Version, stored.ProjectFile, stored.NotCompiled ?? [], stored.FilesWithNoType ?? [],
            [.. (stored.Types ?? []).Select(type => Entry(type, project))]);
    }

    static StoredType Stored(FactsEntry entry, string project) => new(
        RelationText.RefText(entry.Ref, project),
        entry.Local == IsOwn(entry.Ref, project) ? null : entry.Local,
        Listed(entry.Paths),
        entry.Tags.Count == 0 ? null : entry.Tags,
        entry.Relations.Count == 0 ? null : RelationText.Write(entry.Relations, project));

    static FactsEntry Entry(StoredType stored, string project) {
        var type = RelationText.RefOf(stored.Ref, project);
        return new FactsEntry(
            type,
            stored.Local ?? IsOwn(type, project),
            stored.Paths ?? [],
            stored.Tags ?? FactsTags.None,
            FactsWriter.Sorted((stored.Relations ?? []).SelectMany(line => RelationText.Read(line, project))));
    }

    static bool IsOwn(TypeRef type, string project) => type.Assembly == project;

    static IReadOnlyList<string>? Listed(IReadOnlyList<string>? values) => values is { Count: > 0 } ? values : null;
}
