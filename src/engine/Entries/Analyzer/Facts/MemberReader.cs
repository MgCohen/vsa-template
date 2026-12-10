namespace UmpireEngine;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Umpire.CheckModel;

static class MemberReader {
    const string Constructor = ".ctor";

    public static IEnumerable<ISymbol> MembersOf(INamedTypeSymbol type) => type.GetMembers().Where(IsMember);

    public static bool IsPublic(ISymbol member) =>
        member.DeclaredAccessibility is Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal;

    public static string Display(ISymbol member) => member is IFieldSymbol or IPropertySymbol or IEventSymbol
        ? member.Name
        : $"{(member is IMethodSymbol { MethodKind: MethodKind.Constructor or MethodKind.StaticConstructor } ? Constructor : member.Name)}("
            + $"{string.Join(",", ParametersOf(member).Select(p => p.RefKind == RefKind.None ? Shapes.Text(p.Type) : Shapes.Text(p.Type) + "&"))})";

    public static IEnumerable<TypeName> Targets(ISymbol member) =>
        (TypeOf(member) is { } type ? Shapes.TypesOf(type) : []).Concat(ParametersOf(member).SelectMany(p => Shapes.TypesOf(p.Type)));

    static ImmutableArray<IParameterSymbol> ParametersOf(ISymbol member) => member switch {
        IMethodSymbol method => method.Parameters,
        IPropertySymbol property => property.Parameters,
        _ => [],
    };

    static bool IsMember(ISymbol member) => member switch {
        IFieldSymbol field => field.AssociatedSymbol is null && !FactsRows.IsCompilerMade(field.Name),
        IMethodSymbol method => method.AssociatedSymbol is null
            && !(method is { MethodKind: MethodKind.Constructor or MethodKind.StaticConstructor, IsImplicitlyDeclared: true, Parameters.Length: 0 }),
        IPropertySymbol or IEventSymbol => true,
        _ => false,
    };

    static ITypeSymbol? TypeOf(ISymbol member) => member switch {
        IFieldSymbol field => field.Type,
        IPropertySymbol property => property.Type,
        IEventSymbol e => e.Type,
        IMethodSymbol { MethodKind: not (MethodKind.Constructor or MethodKind.StaticConstructor) } method => method.ReturnType,
        _ => null,
    };
}
