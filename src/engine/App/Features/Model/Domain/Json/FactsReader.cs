namespace Umpire.CheckModel;

using Umpire.Architecture;

sealed class FactsReader {
    const string ExposedMember = "a member";

    static readonly HashSet<string> SpecialBases = ["System.Object", "System.ValueType", "System.Enum", "System.Delegate", "System.MulticastDelegate"];

    readonly FactsDocument document;
    readonly IReadOnlyList<FactsEntry> types;
    readonly Dictionary<TypeRef, FactsEntry> byRef = [];
    readonly string project;
    readonly string? target;

    FactsReader(FactsDocument document, string project, string? target) {
        this.document = document;
        this.project = project;
        this.target = target;
        types = document.Types ?? [];
        foreach (var type in types) {
            byRef[type.Ref] = type;
        }
    }

    public static ProjectFacts Read(FactsDocument document, string project, string? target) =>
        new FactsReader(document, project, target).ProjectFacts();

    ProjectFacts ProjectFacts() {
        var local = types.Where(t => t.Local).ToList();
        var files = local.SelectMany(type => type.Paths.Select((path, i) => new Placed(path, Facts(type, i == 0))))
            .GroupBy(p => p.Path, StringComparer.Ordinal)
            .Select(file => new FileFacts(file.Key, false, [.. file.Select(p => p.Type)]))
            .Concat((document.FilesWithNoType ?? []).Select(path => new FileFacts(path, false, [])));
        return CheckModel.ProjectFacts.Of(project, files) with {
            References = [.. types.Where(t => !t.Local).Select(t => t.Ref.Assembly).Distinct(StringComparer.Ordinal)
                .OrderBy(a => a, StringComparer.Ordinal).Select(a => new ProjectReference(a))],
            Unplaced = [.. local.Where(t => t.Paths.Count == 0).Select(t => new UnplacedType(t.Ref.FullName))],
            NotCompiled = document.NotCompiled ?? [],
            ProjectFile = document.ProjectFile,
            Target = target,
            Externals = [.. types.Where(t => !t.Local && t.Relations.Count > 0 && !IsFramework(t.Ref.Assembly)).Select(t => Facts(t, true))],
        };
    }

    TypeFacts Facts(FactsEntry type, bool isFirst) {
        var name = type.TypeName;
        var plus = name.FullName.LastIndexOf('+');
        return new TypeFacts(
            name,
            new TypeLocation(name.Namespace, 0, 0, plus < 0 ? null : name.FullName.Substring(0, plus)),
            Content(type, isFirst),
            isFirst ? [.. type.Relations.Select(r => new ReferenceFact(Of(r.Target), KindOf(r), 0, 0, IsMember(r) ? r.Member ?? ExposedMember : null))] : []);
    }

    TypeContent Content(FactsEntry type, bool isFirst) {
        var direct = type.Relations.FirstOrDefault(r => r.Kind == RelationKind.Base);
        var interfaces = type.Relations.Where(r => r.Kind == RelationKind.Implements).Select(Shape).ToList();
        var tags = type.Tags;
        return new TypeContent(
            FactsTags.KindIn(tags),
            FactsTags.AccessIn(tags),
            tags.Has<TypeTag.Abstract>(),
            tags.Has<TypeTag.Static>(),
            tags.Has<TypeTag.Sealed>(),
            tags.Has<TypeTag.Record>(),
            tags.Has<TypeTag.Partial>(),
            tags.Has<TypeTag.ReadOnly>(),
            tags.Has<TypeTag.RefLike>(),
            [],
            interfaces,
            interfaces,
            [.. new[] { type.TypeName }.Concat(Chain(type)).Concat(interfaces.Select(i => i.Types[0])).Distinct()],
            [.. type.Relations.Where(r => r.Kind is RelationKind.Base or RelationKind.Implements).SelectMany(r => r.Args).Select(Of).Distinct()],
            isFirst ? [.. type.Relations.Where(r => r.Kind is RelationKind.Attribute or RelationKind.MemberAttribute).Select(Attribute)] : [],
            isFirst ? [.. type.Relations.Where(r => r.Kind == RelationKind.Expose).Select(Member)] : [],
            FactsTags.MutableIn(tags),
            direct is null || SpecialBases.Contains(Of(direct.Target).FullName) ? null : Shape(direct));
    }

    IEnumerable<TypeName> Chain(FactsEntry type) {
        var seen = new HashSet<TypeRef>();
        for (var next = Base(type); next is { } target && seen.Add(target); next = byRef.TryGetValue(target, out var entry) ? Base(entry) : null) {
            yield return Of(target);
        }
    }

    static bool IsFramework(string assembly) =>
        assembly is "System" or "netstandard" or "mscorlib"
        || assembly.StartsWith("System.", StringComparison.Ordinal)
        || assembly.StartsWith("Microsoft.", StringComparison.Ordinal);

    static TypeRef? Base(FactsEntry type) => type.Relations.FirstOrDefault(r => r.Kind == RelationKind.Base)?.Target;

    static TypeName Of(TypeRef type) => new(type.FullName, type.Assembly);

    static TypeShape Shape(Relation relation) {
        var target = Of(relation.Target);
        var args = relation.Args.Select(Of).ToList();
        var text = args.Count == 0 ? target.FullName : $"{target.FullName}<{string.Join(",", args.Select(a => a.FullName))}>";
        return new TypeShape(text, [target, .. args]);
    }

    AttributeFact Attribute(Relation relation) => new(
        Of(relation.Target),
        [Of(relation.Target), .. byRef.TryGetValue(relation.Target, out var entry) ? Chain(entry) : []],
        [],
        relation.Kind == RelationKind.MemberAttribute ? relation.Member ?? ExposedMember : null);

    static MemberFact Member(Relation relation) => new(
        relation.Member ?? ExposedMember, MemberKind.Property,
        relation.Access == Umpire.Architecture.Access.Public ? MemberAccess.Public : MemberAccess.Internal,
        [], [], [], false, false, false, false, false, false, false, false, false, 0,
        new TypeShape(Of(relation.Target).FullName, [Of(relation.Target)]));

    static bool IsMember(Relation relation) => relation.Kind is RelationKind.Expose or RelationKind.MemberAttribute;

    static ReferenceKind KindOf(Relation relation) => relation.Kind switch {
        RelationKind.Base => ReferenceKind.Base,
        RelationKind.Implements => ReferenceKind.Interface,
        RelationKind.Attribute or RelationKind.MemberAttribute => ReferenceKind.Attribute,
        RelationKind.Expose => ReferenceKind.Signature,
        _ => ReferenceKind.Type,
    };

    sealed record Placed(string Path, TypeFacts Type);
}
