namespace Model.Infrastructure;

using Facts.Domain.Shared.Dll;
using Umpire.Architecture;
using Umpire.CheckModel;
using DllName = Facts.Domain.Shared.TypeName;

public static class DllProjectFacts {
    const string Constructor = ".ctor";

    public static IReadOnlyList<ProjectFacts> Of(IReadOnlyList<DllFacts> dlls, string block) {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var projects = new List<ProjectFacts>();
        foreach (var dll in dlls) {
            projects.Add(Rows(dll, TypesOf(dll, seen), block, false));
        }
        return projects;
    }

    public static ProjectFacts Library(DllFacts dll, string block) =>
        Rows(dll, TypesOf(dll, new HashSet<string>(StringComparer.Ordinal)), block, true);

    static IReadOnlyList<DllType> TypesOf(DllFacts dll, HashSet<string> seen) =>
        [.. dll.Types.Where(t => Path.IsPathRooted(t.Source.File) && seen.Add(t.Name.FullName))];

    static ProjectFacts Rows(DllFacts dll, IReadOnlyList<DllType> types, string block, bool isLibrary) {
        var sources = dll.Files.Where(f => Path.IsPathRooted(f.Path)).Select(f => BlockPath.Full(f.Path));
        var entries = types.SelectMany(Entries).ToList();
        var byFile = entries.ToLookup(e => BlockPath.Full(e.File), StringComparer.OrdinalIgnoreCase);
        var files = sources.Concat(byFile.Select(e => e.Key)).Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(file => new DllFile(PathOf(block, file, isLibrary), byFile[file].ToList())).ToList();
        var rows = new FactsRows(Path.GetFileNameWithoutExtension(dll.Path), files.SelectMany(f => f.Entries).Select(e => Name(e.Type.Name)));
        var placed = files.SelectMany(f => f.Entries.Select(e => new PlacedEntry(f.Path, e)))
            .Where(p => !FactsRows.IsCompilerMade(Name(p.Entry.Type.Name))).GroupBy(p => p.Entry.Type.Name.FullName);
        foreach (var type in placed) {
            Write(rows, [.. type], isLibrary);
        }
        var merged = files.GroupBy(f => f.Path).Select(g => new FileFacts(g.Key, false, g.Any(f => f.Entries.Count > 0)));
        return rows.Facts(merged);
    }

    static string PathOf(string block, string file, bool isLibrary) =>
        isLibrary ? BlockPath.In("", BlockPath.Of(block, file)).Replace('\\', '/') : BlockPath.Of(block, file);

    static void Write(FactsRows rows, IReadOnlyList<PlacedEntry> placed, bool isLibrary) {
        var type = placed[0].Entry.Type;
        var name = Name(type.Name);
        rows.Local(name, Tags(type, isLibrary), placed.Select(p => p.Path));
        rows.Bases(
            name,
            type.Base is null ? null : [.. type.Base.Types.Select(Name)],
            [.. type.Bases.Select(Name)],
            [.. type.AllInterfaces.Select(i => (IReadOnlyList<TypeName>)[.. i.Types.Select(Name)])],
            [.. type.BaseArguments.Select(Name)]);
        foreach (var entry in placed.Where(p => p.Entry.IsPrimary)) {
            foreach (var attribute in type.Attributes) {
                rows.Attribute(name, [Name(attribute.Type), .. attribute.Bases.Skip(1).Select(Name)], attribute.Member);
            }
            foreach (var member in isLibrary ? [] : type.Members.Where(m => IsExposed(m, name))) {
                rows.Expose(name, IsPublic(member.Access), Display(member), Targets(member));
            }
        }
        foreach (var use in isLibrary ? [] : placed.SelectMany(p => p.Entry.Uses)) {
            rows.Use(name, Name(use.Target));
        }
    }

    static IReadOnlyTagSet<TypeTag> Tags(DllType type, bool isLibrary) {
        var tags = new TagSet<TypeTag>().Add(Kind(type.Kind)).Add(Visibility(type.Access));
        AddIf(tags, type.Traits.IsAbstract, new TypeTag.Abstract());
        AddIf(tags, type.Traits.IsStatic, new TypeTag.Static());
        AddIf(tags, type.Traits.IsSealed, new TypeTag.Sealed());
        AddIf(tags, type.Traits.IsRecord, new TypeTag.Record());
        AddIf(tags, type.Traits.IsReadOnly, new TypeTag.ReadOnly());
        AddIf(tags, type.Traits.IsRefLike, new TypeTag.RefLike());
        AddIf(tags, !isLibrary && type.MutableMembers.Count > 0, new TypeTag.Mutable([.. type.MutableMembers.Distinct(StringComparer.Ordinal)]));
        return tags.ToReadOnly();
    }

    static void AddIf(TagSet<TypeTag> tags, bool condition, TypeTag tag) {
        if (condition) {
            tags.Add(tag);
        }
    }

    static TypeTag.Kind Kind(DllTypeKind kind) => kind switch {
        DllTypeKind.Struct => TypeTag.Kind.Struct,
        DllTypeKind.Interface => TypeTag.Kind.Interface,
        DllTypeKind.Enum => TypeTag.Kind.Enum,
        DllTypeKind.Delegate => TypeTag.Kind.Delegate,
        _ => TypeTag.Kind.Class,
    };

    static TypeTag.Visibility Visibility(DllAccess access) => access switch {
        DllAccess.Private => TypeTag.Visibility.Private,
        DllAccess.PrivateProtected => TypeTag.Visibility.PrivateProtected,
        DllAccess.Protected => TypeTag.Visibility.Protected,
        DllAccess.Internal => TypeTag.Visibility.Internal,
        DllAccess.ProtectedInternal => TypeTag.Visibility.ProtectedInternal,
        _ => TypeTag.Visibility.Public,
    };

    static bool IsPublic(DllAccess access) => access is DllAccess.Public or DllAccess.Protected or DllAccess.ProtectedInternal;

    static bool IsExposed(DllMember member, TypeName owner) =>
        !member.Traits.IsImplicit && !FactsRows.IsCompilerMade(member.Name) && member.Implements.All(i => i.Assembly == owner.Assembly);

    static string Display(DllMember member) => member.Kind is DllMemberKind.Field or DllMemberKind.Property or DllMemberKind.Event
        ? member.Name
        : $"{(member.Kind == DllMemberKind.Constructor ? Constructor : member.Name)}("
            + $"{string.Join(",", member.Parameters.Select(p => p.Passing is null ? p.Type.Text : p.Type.Text + "&"))})";

    static IEnumerable<TypeName> Targets(DllMember member) =>
        (member.Type?.Types ?? []).Concat(member.Parameters.SelectMany(p => p.Type.Types)).Select(Name);

    static IEnumerable<Entry> Entries(DllType type) {
        var primary = BlockPath.Full(type.Source.File);
        var byFile = type.Uses.GroupBy(u => Path.IsPathRooted(u.File) ? BlockPath.Full(u.File) : primary, StringComparer.OrdinalIgnoreCase)
            .ToList();
        yield return new Entry(type.Source.File, type, true,
            [.. byFile.Where(g => string.Equals(g.Key, primary, StringComparison.OrdinalIgnoreCase)).SelectMany(g => g)]);
        foreach (var other in byFile.Where(g => !string.Equals(g.Key, primary, StringComparison.OrdinalIgnoreCase))) {
            yield return new Entry(other.Key, type, false, [.. other]);
        }
    }

    static TypeName Name(DllName name) => new(name.FullName, name.Assembly);

    sealed record Entry(string File, DllType Type, bool IsPrimary, IReadOnlyList<DllUse> Uses);

    sealed record DllFile(string Path, IReadOnlyList<Entry> Entries);

    sealed record PlacedEntry(string Path, Entry Entry);
}
