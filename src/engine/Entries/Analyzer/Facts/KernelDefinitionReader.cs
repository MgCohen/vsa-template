namespace UmpireEngine;

using Microsoft.CodeAnalysis;
using TypeKind = Microsoft.CodeAnalysis.TypeKind;

static class KernelDefinitionReader {
    const string AppEntryType = "Umpire.Kernels.IAppEntry`1";
    const string DefinitionBaseType = "Umpire.Kernels.Definition`1";

    public static string? Read(Compilation compilation) {
        var entry = compilation.GetTypeByMetadataName(AppEntryType);
        var architecture = compilation.GetTypeByMetadataName(DefinitionBaseType);
        if (entry is null || architecture is null || AppKernel(compilation, entry) is not { } kernel) {
            return null;
        }
        var found = Architectures(compilation, architecture).ToList();
        foreach (var current in KernelChain(kernel)) {
            var matches = found.Where(f => SymbolEqualityComparer.Default.Equals(f.Kernel, current)).ToList();
            var roots = matches.Where(m => !matches.Any(other => other != m && Inherits(m.Type, other.Type))).ToList();
            if (roots.Count > 0) {
                return roots.Count == 1 ? Symbols.NameOf(roots[0].Type).FullName : null;
            }
        }
        return null;
    }

    // The kernel chain of the app class, most derived first: selection (b) matches it to the kernel field of the
    // architecture files in State/Architectures/ (U-2, P-3).
    public static IReadOnlyList<string> Kernels(Compilation compilation) =>
        compilation.GetTypeByMetadataName(AppEntryType) is { } entry && AppKernel(compilation, entry) is { } kernel
            ? [.. KernelChain(kernel).Select(type => Symbols.NameOf(type).FullName)]
            : [];

    static INamedTypeSymbol? AppKernel(Compilation compilation, INamedTypeSymbol entry) =>
        Symbols.TypesOf(compilation.Assembly.GlobalNamespace)
            .Where(type => type.TypeKind == TypeKind.Class && !type.IsAbstract)
            .SelectMany(type => type.AllInterfaces)
            .Where(i => SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, entry))
            .Select(i => i.TypeArguments[0]).OfType<INamedTypeSymbol>()
            .FirstOrDefault(kernel => kernel.TypeKind != TypeKind.TypeParameter);

    static IEnumerable<INamedTypeSymbol> KernelChain(INamedTypeSymbol kernel) {
        for (var current = kernel; current is { SpecialType: not SpecialType.System_Object }; current = current.BaseType) {
            yield return current.OriginalDefinition;
        }
    }

    static IEnumerable<DefinitionOfKernel> Architectures(Compilation compilation, INamedTypeSymbol architecture) {
        var holder = architecture.ContainingAssembly;
        var assemblies = new[] { compilation.Assembly }.Concat(compilation.SourceModule.ReferencedAssemblySymbols)
            .Where(a => SymbolEqualityComparer.Default.Equals(a, holder) || a.Modules.Any(m => m.ReferencedAssemblySymbols
                .Any(r => SymbolEqualityComparer.Default.Equals(r, holder))));
        foreach (var assembly in assemblies) {
            foreach (var type in Symbols.TypesOf(assembly.GlobalNamespace).Where(t => t.TypeKind == TypeKind.Class && !t.IsGenericType)) {
                if (KernelOf(type, architecture) is { } kernel) {
                    yield return new DefinitionOfKernel(type, kernel);
                }
            }
        }
    }

    static INamedTypeSymbol? KernelOf(INamedTypeSymbol type, INamedTypeSymbol architecture) {
        for (var current = type.BaseType; current is not null; current = current.BaseType) {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, architecture)) {
                return current.TypeArguments[0] is INamedTypeSymbol { TypeKind: not TypeKind.TypeParameter } kernel
                    ? kernel.OriginalDefinition
                    : null;
            }
        }
        return null;
    }

    static bool Inherits(INamedTypeSymbol type, INamedTypeSymbol other) =>
        Symbols.BasesOf(type).Any(b => SymbolEqualityComparer.Default.Equals(b.OriginalDefinition, other));

    sealed record DefinitionOfKernel(INamedTypeSymbol Type, INamedTypeSymbol Kernel);
}
