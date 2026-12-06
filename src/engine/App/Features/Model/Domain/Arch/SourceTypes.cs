namespace Umpire.CheckModel.Arch;

using Umpire.Architecture;

public sealed record SourceTypes(IReadOnlyList<SourceType> Local, IReadOnlyList<ArchType> All) {
    public static SourceTypes Of(IReadOnlyList<LoadedFacts> facts) {
        var local = new List<SourceType>();
        var all = new List<ArchType>();
        var seen = new HashSet<TypeRef>();
        foreach (var loaded in facts) {
            var document = FactsWriter.Document(loaded.ProjectFacts, new FactsId(loaded.ProjectFacts.Project));
            foreach (var entry in document.Types ?? []) {
                all.Add(entry.Type);
                if (entry.Local && seen.Add(entry.Ref)) {
                    var paths = entry.Paths.Select(p => BlockPath.In(loaded.Root, p)).Order(StringComparer.Ordinal);
                    local.Add(new SourceType(entry.Type, [.. paths]));
                }
            }
        }
        return new SourceTypes(local, all);
    }
}
