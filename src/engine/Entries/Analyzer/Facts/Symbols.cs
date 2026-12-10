namespace UmpireEngine;

using Microsoft.CodeAnalysis;
using Umpire.Architecture;
using Umpire.CheckModel;
using TypeKind = Microsoft.CodeAnalysis.TypeKind;

static class Symbols {
    public static TypeName NameOf(INamedTypeSymbol type) {
        var definition = (IsExtensionBlock(type) ? type.ContainingType : type).OriginalDefinition;
        return new TypeName(FullName(definition), definition.ContainingAssembly?.Name ?? "");
    }

    public static IEnumerable<INamedTypeSymbol> TypesOf(INamespaceSymbol space) =>
        space.GetNamespaceMembers().SelectMany(TypesOf).Concat(space.GetTypeMembers().SelectMany(WithNested));

    static bool IsExtensionBlock(INamedTypeSymbol type) => type.Name.Length == 0 && type.ContainingType is not null;

    public static IEnumerable<INamedTypeSymbol> Named(ITypeSymbol? type) {
        switch (type) {
            case IArrayTypeSymbol array:
                return Named(array.ElementType);
            case IPointerTypeSymbol pointer:
                return Named(pointer.PointedAtType);
            case IFunctionPointerTypeSymbol function:
                return Named(function.Signature.ReturnType).Concat(function.Signature.Parameters.SelectMany(p => Named(p.Type)));
            case INamedTypeSymbol { IsAnonymousType: true } anonymous:
                return anonymous.GetMembers().OfType<IPropertySymbol>().SelectMany(p => Named(p.Type));
            case INamedTypeSymbol { TypeKind: not TypeKind.Error } named:
                return new[] { named }.Concat(Arguments(named).SelectMany(Named));
            default:
                return [];
        }
    }

    public static IEnumerable<ITypeSymbol> Arguments(INamedTypeSymbol type) =>
        type.ContainingType is { } outer ? Arguments(outer).Concat(type.TypeArguments) : type.TypeArguments;

    public static IEnumerable<INamedTypeSymbol> BasesOf(INamedTypeSymbol type) {
        for (var current = type.BaseType; current is { SpecialType: not SpecialType.System_Object }; current = current.BaseType) {
            yield return current;
        }
    }

    public static TypeTag.Visibility VisibilityOf(ISymbol symbol) => symbol.DeclaredAccessibility switch {
        Accessibility.Public => TypeTag.Visibility.Public,
        Accessibility.Protected => TypeTag.Visibility.Protected,
        Accessibility.ProtectedOrInternal => TypeTag.Visibility.ProtectedInternal,
        Accessibility.Internal => TypeTag.Visibility.Internal,
        Accessibility.ProtectedAndInternal => TypeTag.Visibility.PrivateProtected,
        _ => TypeTag.Visibility.Private,
    };

    static IEnumerable<INamedTypeSymbol> WithNested(INamedTypeSymbol type) =>
        new[] { type }.Concat(type.GetTypeMembers().Where(t => !IsExtensionBlock(t)).SelectMany(WithNested));

    static string FullName(INamedTypeSymbol type) {
        if (type.ContainingType is { } outer) {
            return $"{FullName(outer)}+{type.MetadataName}";
        }
        return type.ContainingNamespace is { IsGlobalNamespace: false } space
            ? $"{space.ToDisplayString()}.{type.MetadataName}"
            : type.MetadataName;
    }
}
