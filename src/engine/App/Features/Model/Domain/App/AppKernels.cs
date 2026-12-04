namespace Umpire.CheckModel;

public static class AppKernels {
    const string AppEntryType = "Umpire.Kernels.IAppEntry`1";

    public static IReadOnlyList<string> Of(IEnumerable<ProjectFacts> facts, IEnumerable<ProjectFacts>? known = null) {
        var all = facts.ToList();
        var lookup = known is null ? all : [.. all, .. known];
        var types = lookup.SelectMany(s => s.Files.SelectMany(f => f.Types)).Concat(lookup.SelectMany(s => s.Externals ?? []))
            .GroupBy(t => t.Name.FullName, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var kernel = all.SelectMany(s => s.Files.SelectMany(f => f.Types))
            .Where(t => t.Content is { Kind: TypeKind.Class, IsAbstract: false })
            .SelectMany(t => t.Content.AllInterfaces)
            .FirstOrDefault(i => i.Types.Count > 1 && i.Types[0].FullName == AppEntryType)?.Types[1];
        if (kernel is null) {
            return [];
        }
        return types.TryGetValue(kernel.FullName, out var kernelType)
            ? [.. kernelType.Content.Bases.Where(b => !kernelType.Content.AllInterfaces.Any(i => i.Types[0] == b) && b.FullName != "System.Object").Select(b => b.FullName)]
            : [kernel.FullName];
    }
}
