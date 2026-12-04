namespace Umpire.CheckModel;

sealed class FactsReader {
    const string ExposedMember = "a member";

    static readonly HashSet<string> SpecialBases = ["System.Object", "System.ValueType", "System.Enum", "System.Delegate", "System.MulticastDelegate"];

    readonly FactsDocument document;
    readonly IReadOnlyList<FactsEntry> types;
    readonly string project;
    readonly string? target;

    FactsReader(FactsDocument document, string project, string? target) {
        this.document = document;
        this.project = project;
        this.target = target;
        types = document.Types ?? [];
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
            References = [.. types.Where(t => !t.Local).Select(t => t.Assembly).Distinct(StringComparer.Ordinal)
                .OrderBy(a => a, StringComparer.Ordinal).Select(a => new ProjectReference(a))],
            Unplaced = [.. local.Where(t => t.Paths.Count == 0).Select(t => new UnplacedType(t.Name))],
            NotCompiled = document.NotCompiled ?? [],
            ProjectFile = document.ProjectFile,
            Target = target,
            Externals = [.. types.Where(t => !t.Local && t.Relations.Count > 0 && !IsFramework(t.Assembly)).Select(t => Facts(t, true))],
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
        var direct = type.Relations.FirstOrDefault(r => r.Type == FactsRelation.Base);
        var interfaces = type.Relations.Where(r => r.Type == FactsRelation.Implements).Select(Shape).ToList();
        var tags = type.Tags;
        return new TypeContent(
            FactsTags.KindIn(tags),
            FactsTags.AccessIn(tags),
            FactsTags.Has(tags, FactsTags.Abstract),
            FactsTags.Has(tags, FactsTags.Static),
            FactsTags.Has(tags, FactsTags.Sealed),
            FactsTags.Has(tags, FactsTags.Record),
            FactsTags.Has(tags, FactsTags.Partial),
            FactsTags.Has(tags, FactsTags.ReadOnly),
            FactsTags.Has(tags, FactsTags.RefLike),
            [],
            interfaces,
            interfaces,
            [.. new[] { type.TypeName }.Concat(Chain(type)).Concat(interfaces.Select(i => i.Types[0])).Distinct()],
            [.. type.Relations.Where(r => r.Type is FactsRelation.Base or FactsRelation.Implements).SelectMany(r => r.Args).Select(Of).Distinct()],
            isFirst ? [.. type.Relations.Where(r => r.Type is FactsRelation.Attribute or FactsRelation.MemberAttribute).Select(Attribute)] : [],
            isFirst ? [.. type.Relations.Where(r => r.Type == FactsRelation.Expose).Select(Member)] : [],
            FactsTags.MutableIn(tags),
            direct is null || SpecialBases.Contains(Of(direct.Target).FullName) ? null : Shape(direct));
    }

    IEnumerable<TypeName> Chain(FactsEntry type) {
        var seen = new HashSet<int>();
        for (var next = Base(type); next is { } index && seen.Add(index); next = Base(types[index])) {
            yield return types[index].TypeName;
        }
    }

    static bool IsFramework(string assembly) =>
        assembly is "System" or "netstandard" or "mscorlib"
        || assembly.StartsWith("System.", StringComparison.Ordinal)
        || assembly.StartsWith("Microsoft.", StringComparison.Ordinal);

    static int? Base(FactsEntry type) => type.Relations.FirstOrDefault(r => r.Type == FactsRelation.Base)?.Target;

    TypeName Of(int index) => types[index].TypeName;

    TypeShape Shape(FactsRelation relation) {
        var target = Of(relation.Target);
        var args = relation.Args.Select(Of).ToList();
        var text = args.Count == 0 ? target.FullName : $"{target.FullName}<{string.Join(",", args.Select(a => a.FullName))}>";
        return new TypeShape(text, [target, .. args]);
    }

    AttributeFact Attribute(FactsRelation relation) => new(
        Of(relation.Target),
        [Of(relation.Target), .. Chain(types[relation.Target])],
        [],
        relation.Type == FactsRelation.MemberAttribute ? relation.Member ?? ExposedMember : null);

    MemberFact Member(FactsRelation relation) => new(
        relation.Member ?? ExposedMember, MemberKind.Property,
        relation.Access == FactsRelation.Public ? MemberAccess.Public : MemberAccess.Internal,
        [], [], [], false, false, false, false, false, false, false, false, false, 0,
        new TypeShape(Of(relation.Target).FullName, [Of(relation.Target)]));

    static bool IsMember(FactsRelation relation) => relation.Type is FactsRelation.Expose or FactsRelation.MemberAttribute;

    static ReferenceKind KindOf(FactsRelation relation) => relation.Type switch {
        FactsRelation.Base => ReferenceKind.Base,
        FactsRelation.Implements => ReferenceKind.Interface,
        FactsRelation.Attribute or FactsRelation.MemberAttribute => ReferenceKind.Attribute,
        FactsRelation.Expose => ReferenceKind.Signature,
        _ => ReferenceKind.Type,
    };

    sealed record Placed(string Path, TypeFacts Type);
}
