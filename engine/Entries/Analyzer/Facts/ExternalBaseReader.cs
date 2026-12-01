namespace UmpireEngine;

using Microsoft.CodeAnalysis;
using Umpire.CheckModel;
using TypeKind = Microsoft.CodeAnalysis.TypeKind;

static class ExternalBaseReader {
    public static IReadOnlyDictionary<TypeName, IReadOnlyList<TypeName>> Read(Compilation compilation, Snapshot full) {
        var assemblies = compilation.SourceModule.ReferencedAssemblySymbols
            .GroupBy(a => a.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var own = compilation.AssemblyName ?? "";
        var names = full.Files.SelectMany(f => f.Types).SelectMany(NamesOf)
            .Where(name => name.Assembly.Length > 0 && name.Assembly != own).Distinct();
        var found = new Dictionary<TypeName, IReadOnlyList<TypeName>>();
        foreach (var name in names) {
            if (assemblies.TryGetValue(name.Assembly, out var assembly) && assembly.GetTypeByMetadataName(name.FullName) is { } type) {
                found[name] = Chain(type);
            }
        }
        return found;
    }

    static IEnumerable<TypeName> NamesOf(TypeFacts type) =>
        type.Content.Bases.Concat(type.Content.BaseArguments).Concat(type.References.Select(r => r.Target));

    static IReadOnlyList<TypeName> Chain(INamedTypeSymbol type) {
        IEnumerable<INamedTypeSymbol> root = type.TypeKind is TypeKind.Class or TypeKind.Delegate
            && (Symbols.BasesOf(type).LastOrDefault() ?? type).BaseType is { SpecialType: SpecialType.System_Object } objectType
            ? [objectType]
            : [];
        return [.. new[] { type }.Concat(Symbols.BasesOf(type)).Concat(root).Concat(type.AllInterfaces).Select(Symbols.NameOf).Distinct()];
    }
}
