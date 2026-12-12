namespace UmpireEngine;

using Microsoft.CodeAnalysis;
using Umpire.CheckModel;

static class Shapes {
    public static IReadOnlyList<TypeName> TypesOf(ITypeSymbol type) => [.. Symbols.Named(type).Select(Symbols.NameOf).Distinct()];

    public static string Text(ITypeSymbol type) => type switch {
        IArrayTypeSymbol array => $"{Text(array.ElementType)}[{new string(',', array.Rank - 1)}]",
        IPointerTypeSymbol pointer => Text(pointer.PointedAtType) + "*",
        INamedTypeSymbol { IsAnonymousType: false } named => NamedText(named),
        _ => type.ToDisplayString(),
    };

    static string NamedText(INamedTypeSymbol type) {
        var name = Symbols.NameOf(type).FullName;
        var arguments = Symbols.Arguments(type).ToList();
        return arguments.Count == 0 ? name : $"{name}<{string.Join(",", arguments.Select(Text))}>";
    }
}
