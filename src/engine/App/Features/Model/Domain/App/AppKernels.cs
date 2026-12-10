namespace Umpire.CheckModel;

using Umpire.Architecture;

public static class AppKernels {
    const string AppEntryType = "Umpire.Kernels.IAppEntry`1";

    public static IReadOnlyList<string> Of(IEnumerable<ProjectFacts> facts, IEnumerable<ProjectFacts>? known = null) {
        var all = facts.ToList();
        var lookup = known is null ? all : [.. all, .. known];
        var types = lookup.SelectMany(s => s.Types).GroupBy(t => t.Ref).ToDictionary(g => g.Key, g => g.OrderByDescending(t => t.Local).ThenBy(t => t.Relations.Count == 0).First().Type);
        var kernel = all.SelectMany(s => s.Local.Where(t => t.Paths.Count > 0).OrderBy(t => t.Paths[0], StringComparer.Ordinal))
            .Where(t => t.Tags.Has(TypeTag.Kind.Class) && !t.Tags.Has<TypeTag.Abstract>())
            .SelectMany(t => t.Relations.Where(r => r.Kind == RelationKind.Implements))
            .FirstOrDefault(r => r.Args.Count > 0 && r.Target.FullName == AppEntryType)?.Args[0];
        if (kernel is null) {
            return [];
        }
        if (!types.TryGetValue(kernel, out var kernelType)) {
            return [kernel.FullName];
        }
        var interfaces = new HashSet<TypeRef>(kernelType.Relations.Where(r => r.Kind == RelationKind.Implements).Select(r => r.Target));
        return [.. new Lineage(types.Values).Of(kernelType).Where(b => !interfaces.Contains(b) && b.FullName != "System.Object").Select(b => b.FullName)];
    }
}
