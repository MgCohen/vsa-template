namespace UmpireEngine;

using Microsoft.CodeAnalysis;
using Umpire.CheckModel;

// The external types in the base chains and the interface lists of the own types, each one time.
// Framework types are left out: a chain stops at the first framework type.
static class ExternalBaseReader {
    public static IReadOnlyDictionary<TypeName, IReadOnlyList<TypeName>> Read(Compilation compilation, Snapshot full) {
        var assemblies = compilation.SourceModule.ReferencedAssemblySymbols
            .GroupBy(a => a.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var own = compilation.AssemblyName ?? "";
        var names = full.Files.SelectMany(f => f.Types).SelectMany(t => t.Content.Bases)
            .Where(name => name.Assembly.Length > 0 && name.Assembly != own && !IsFramework(name.Assembly)).Distinct();
        var found = new Dictionary<TypeName, IReadOnlyList<TypeName>>();
        foreach (var name in names) {
            if (assemblies.TryGetValue(name.Assembly, out var assembly) && assembly.GetTypeByMetadataName(name.FullName) is { } type) {
                found[name] = Chain(type);
            }
        }
        return found;
    }

    public static bool IsFramework(string assembly) =>
        assembly is "System" or "netstandard" or "mscorlib"
        || assembly.StartsWith("System.", StringComparison.Ordinal)
        || assembly.StartsWith("Microsoft.", StringComparison.Ordinal);

    static IReadOnlyList<TypeName> Chain(INamedTypeSymbol type) {
        var bases = Symbols.BasesOf(type).TakeWhile(b => !IsFramework(b.ContainingAssembly?.Name ?? ""));
        var interfaces = type.AllInterfaces.Where(i => !IsFramework(i.ContainingAssembly?.Name ?? ""));
        return [.. new[] { type }.Concat(bases).Concat(interfaces).Select(Symbols.NameOf).Distinct()];
    }
}
