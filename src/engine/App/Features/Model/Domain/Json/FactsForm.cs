namespace Umpire.CheckModel;

using Umpire.Architecture;

public static class FactsForm {
    public static StoredFacts Stored(FactsDocument document) {
        var project = document.Id.Project;
        var types = document.Types ?? [];
        var kept = types.Where(type => !IsReferenceOnly(type)).ToList();
        var covered = new HashSet<string>(
            kept.Where(type => !type.Local).Select(type => type.Ref.Assembly), StringComparer.Ordinal);
        var references = (document.References ?? [])
            .Concat(types.Where(IsReferenceOnly).Select(type => type.Ref.Assembly))
            .Where(assembly => !covered.Contains(assembly))
            .Distinct(StringComparer.Ordinal).OrderBy(assembly => assembly, StringComparer.Ordinal).ToList();
        return new StoredFacts(
            document.Version, document.Id, document.ProjectFile,
            Listed(document.NotCompiled), Listed(document.FilesWithNoType), Listed(references),
            [.. kept.Select(type => Stored(type, project))]);
    }

    public static FactsDocument Document(StoredFacts stored) {
        var project = stored.Id.Project;
        return new FactsDocument(
            stored.Id, stored.Version, stored.ProjectFile, stored.NotCompiled ?? [], stored.FilesWithNoType ?? [],
            [.. (stored.Types ?? []).Select(type => Entry(type, project))], stored.References ?? []);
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

    static bool IsReferenceOnly(FactsEntry type) =>
        !type.Local && type.Relations.Count == 0 && type.Paths.Count == 0 && type.Tags.Count == 0;

    static IReadOnlyList<string>? Listed(IReadOnlyList<string>? values) => values is { Count: > 0 } ? values : null;
}
