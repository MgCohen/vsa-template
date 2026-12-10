namespace UmpireEngine;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Umpire.Architecture;
using Umpire.CheckModel;
using TypeKind = Microsoft.CodeAnalysis.TypeKind;

sealed class RowReader {
    readonly INamedTypeSymbol type;
    readonly SourcePlaces places;
    readonly TypeName name;
    readonly Lazy<ILookup<ISymbol, TypeName>> implements;
    readonly Lazy<TypeBases> bases;

    public RowReader(INamedTypeSymbol type, SourcePlaces places) {
        this.type = type;
        this.places = places;
        name = Symbols.NameOf(type);
        implements = new(() => Implemented().ToLookup(i => i.Member, i => i.Interface, SymbolEqualityComparer.Default));
        bases = new(() => new TypeBases(
            type.BaseType is { SpecialType: SpecialType.None } baseType ? Shapes.TypesOf(baseType) : null,
            [.. Bases().Select(Symbols.NameOf).Distinct()],
            [.. type.AllInterfaces.Select(Shapes.TypesOf)],
            [.. BaseArguments().Select(Symbols.NameOf).Distinct()]));
    }

    public TypeName Name => name;

    public void Write(FactsRows rows, PlacedType placed, RowParts parts) {
        var tags = Tags(parts.HasMembers);
        foreach (var file in placed.Files) {
            rows.Local(name, tags, file.File);
        }
        rows.Bases(name, bases.Value.Direct, bases.Value.All, bases.Value.Interfaces, bases.Value.Arguments);
        foreach (var attribute in AttributeReader.Of(type).Where(a => a.Data.AttributeClass is { TypeKind: not TypeKind.Error } && IsIn(a.Data, placed))) {
            rows.Attribute(name, AttributeReader.TypeAndBases(attribute), attribute.Member);
        }
        if (parts.HasMembers) {
            foreach (var member in MemberReader.MembersOf(type).Where(m => IsIn(m, placed) && IsExposed(m))) {
                rows.Expose(name, MemberReader.IsPublic(member), MemberReader.Display(member), MemberReader.Targets(member));
            }
        }
        foreach (var use in parts.Uses) {
            rows.Use(name, use.Target, use.File);
        }
    }

    IReadOnlyTagSet<TypeTag> Tags(bool hasMutable) {
        var tags = new TagSet<TypeTag>().Add(Kind).Add(Symbols.VisibilityOf(type));
        AddIf(tags, type.IsAbstract && !type.IsStatic, new TypeTag.Abstract());
        AddIf(tags, type.IsStatic, new TypeTag.Static());
        AddIf(tags, type.IsSealed && !type.IsStatic, new TypeTag.Sealed());
        AddIf(tags, type.IsRecord, new TypeTag.Record());
        AddIf(tags, IsPartial, new TypeTag.Partial());
        AddIf(tags, type.IsReadOnly, new TypeTag.ReadOnly());
        AddIf(tags, type.IsRefLikeType, new TypeTag.RefLike());
        var mutable = hasMutable ? MutableMembers.Of(type).ToList() : [];
        AddIf(tags, mutable.Count > 0, new TypeTag.Mutable([.. mutable]));
        return tags.ToReadOnly();
    }

    static void AddIf(TagSet<TypeTag> tags, bool condition, TypeTag tag) {
        if (condition) {
            tags.Add(tag);
        }
    }

    TypeTag.Kind Kind => type.TypeKind switch {
        TypeKind.Struct => TypeTag.Kind.Struct,
        TypeKind.Interface => TypeTag.Kind.Interface,
        TypeKind.Enum => TypeTag.Kind.Enum,
        TypeKind.Delegate => TypeTag.Kind.Delegate,
        _ => TypeTag.Kind.Class,
    };

    bool IsPartial => type.DeclaringSyntaxReferences.Select(r => r.GetSyntax())
        .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.MemberDeclarationSyntax>()
        .Any(s => s.Modifiers.Any(SyntaxKind.PartialKeyword));

    bool IsExposed(ISymbol member) =>
        !member.IsImplicitlyDeclared && !FactsRows.IsCompilerMade(member.Name)
        && implements.Value[member].All(i => i.Assembly == name.Assembly);

    bool IsIn(AttributeData attribute, PlacedType placed) =>
        attribute.ApplicationSyntaxReference is { } reference ? placed.Has(places.FileOf(reference.SyntaxTree)) : placed.HasFirst;

    bool IsIn(ISymbol member, PlacedType placed) =>
        member.Locations.FirstOrDefault(l => l.IsInSource) is { SourceTree: { } tree } && !member.IsImplicitlyDeclared
            ? placed.Has(places.FileOf(tree))
            : placed.HasFirst;

    IEnumerable<INamedTypeSymbol> Bases() => new[] { type }.Concat(Symbols.BasesOf(type)).Concat(Root()).Concat(type.AllInterfaces);

    IEnumerable<INamedTypeSymbol> Root() =>
        type.TypeKind is TypeKind.Class or TypeKind.Delegate && Symbols.BasesOf(type).LastOrDefault() is var last
            && (last ?? type).BaseType is { SpecialType: SpecialType.System_Object } root
            ? [root]
            : [];

    IEnumerable<INamedTypeSymbol> BaseArguments() => Symbols.BasesOf(type).Concat(type.AllInterfaces)
        .SelectMany(b => b.TypeArguments).SelectMany(a => Symbols.Named(a).Take(1));

    IEnumerable<Implementation> Implemented() {
        if (type.TypeKind == TypeKind.Interface) {
            yield break;
        }
        foreach (var declared in type.AllInterfaces) {
            foreach (var member in declared.GetMembers()) {
                if (type.FindImplementationForInterfaceMember(member) is { } own
                    && SymbolEqualityComparer.Default.Equals(own.ContainingType, type)) {
                    yield return new Implementation(own, Symbols.NameOf(declared));
                }
            }
        }
    }

    sealed record Implementation(ISymbol Member, TypeName Interface);

    sealed record TypeBases(
        IReadOnlyList<TypeName>? Direct, IReadOnlyList<TypeName> All, IReadOnlyList<IReadOnlyList<TypeName>> Interfaces,
        IReadOnlyList<TypeName> Arguments);
}
