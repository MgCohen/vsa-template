namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record SourceTypes(IReadOnlyList<SourceType> Local, IReadOnlyList<ArchType> All) {
    public static SourceTypes Of(IReadOnlyList<LoadedFacts> facts) {
        var local = new List<SourceType>();
        var all = new List<ArchType>();
        var seen = new HashSet<TypeRef>();
        foreach (var loaded in facts) {
            foreach (var entry in loaded.ProjectFacts.Types) {
                all.Add(entry.Type);
                if (entry.Local && entry.Paths.Count > 0 && seen.Add(entry.Ref)) {
                    var paths = entry.Paths.Select(p => BlockPath.In(loaded.Root, p)).Order(StringComparer.Ordinal);
                    local.Add(new SourceType(entry.Type, [.. paths]));
                }
            }
        }
        return new SourceTypes(local, all);
    }
}
