namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed class FactsRows {
    const string CompilerName = "<";

    readonly string project;
    readonly HashSet<TypeName> declared;
    readonly Dictionary<TypeName, List<Pending>> relations = [];
    readonly HashSet<TypeName> local = [];
    readonly Dictionary<TypeName, IReadOnlyList<string>> paths = [];
    readonly Dictionary<TypeName, IReadOnlyTagSet<TypeTag>> tags = [];
    readonly HashSet<TypeName> named = [];

    public FactsRows(string project, IEnumerable<TypeName> declared) {
        this.project = project;
        this.declared = [.. declared];
    }

    public static bool IsCompilerMade(TypeName name) => name.FullName.IndexOf(CompilerName, StringComparison.Ordinal) >= 0;

    public static bool IsCompilerMade(string memberName) => memberName.StartsWith(CompilerName, StringComparison.Ordinal);

    public void Local(TypeName name, IReadOnlyTagSet<TypeTag> typeTags, IEnumerable<string> typePaths) {
        local.Add(name);
        named.Add(name);
        tags[name] = typeTags;
        paths[name] = [.. typePaths];
    }

    public void Unplaced(string fullName) {
        var name = new TypeName(fullName, project);
        if (!local.Contains(name) && !IsCompilerMade(name)) {
            local.Add(name);
            named.Add(name);
        }
    }

    public void Bases(
        TypeName name, IReadOnlyList<TypeName>? direct, IReadOnlyList<TypeName> bases,
        IReadOnlyList<IReadOnlyList<TypeName>> interfaces, IReadOnlyList<TypeName> baseArguments) {
        var implemented = new HashSet<TypeName>(interfaces.Where(i => i.Count > 0).Select(i => i[0]));
        var chain = bases.Skip(1).Where(b => !implemented.Contains(b) && b != name).ToList();
        var attached = new HashSet<TypeName>(interfaces.SelectMany(i => Args(i, baseArguments)));
        if (direct is { Count: > 0 }) {
            attached.UnionWith(Args(direct, baseArguments));
            Add(name, RelationKind.Base, direct[0], [.. Args(direct, baseArguments), .. Rest(baseArguments, attached)]);
        } else if (chain.Count > 0) {
            Add(name, RelationKind.Base, chain[0], Rest(baseArguments, attached));
        }
        for (var i = 0; i + 1 < chain.Count; i++) {
            Outside(chain[i], chain[i + 1]);
        }
        foreach (var shape in interfaces.Where(i => i.Count > 0)) {
            Add(name, RelationKind.Implements, shape[0], Args(shape, baseArguments));
        }
        foreach (var argument in baseArguments) {
            Add(name, RelationKind.Use, argument, []);
        }
    }

    public void Attribute(TypeName owner, IReadOnlyList<TypeName> typeAndBases, string? member) {
        Add(owner, member is null ? RelationKind.Attribute : RelationKind.MemberAttribute, typeAndBases[0], [], member: member);
        for (var i = 1; i + 1 < typeAndBases.Count; i++) {
            Outside(typeAndBases[i], typeAndBases[i + 1]);
        }
        if (typeAndBases.Count > 1) {
            Outside(typeAndBases[0], typeAndBases[1]);
        }
    }

    public void Expose(TypeName owner, bool isPublic, string display, IEnumerable<TypeName> targets) {
        foreach (var target in targets) {
            Add(owner, RelationKind.Expose, target, [], isPublic ? Access.Public : Access.Internal, MemberText.Of(display));
        }
    }

    public void Use(TypeName owner, TypeName target) => Add(owner, RelationKind.Use, target, []);

    public ProjectFacts Facts(IEnumerable<FileFacts> files) {
        var order = named.OrderBy(n => n.FullName, StringComparer.Ordinal).ThenBy(n => n.Assembly, StringComparer.Ordinal).ToList();
        return ProjectFacts.Of(project, files, order.Select(Entry));
    }

    static TypeRef RefOf(TypeName name) => new(name.FullName, name.Assembly);

    static bool HasNoRef(TypeName name) => IsCompilerMade(name) || name.Assembly.Length == 0;

    static IReadOnlyList<TypeName> Args(IReadOnlyList<TypeName> shape, IReadOnlyList<TypeName> baseArguments) =>
        [.. shape.Skip(1).Where(baseArguments.Contains).Distinct()];

    static IReadOnlyList<TypeName> Rest(IReadOnlyList<TypeName> baseArguments, HashSet<TypeName> attached) =>
        [.. baseArguments.Where(a => !attached.Contains(a)).Distinct()];

    static IReadOnlyList<Relation> Relations(List<Pending> list) {
        var kept = list.Where(r => r.Kind != RelationKind.Use || !list.Any(o => o.Kind != RelationKind.Use && o.Target == r.Target));
        return FactsWriter.Sorted(kept.Select(r => new Relation(r.Kind, RefOf(r.Target), [.. r.Args.Select(RefOf)], r.Access, r.Member)));
    }

    FactsEntry Entry(TypeName name) => new(
        RefOf(name),
        local.Contains(name),
        paths.TryGetValue(name, out var files) ? [.. files.Distinct(StringComparer.Ordinal).OrderBy(f => f, StringComparer.Ordinal)] : [],
        tags.TryGetValue(name, out var found) ? found : FactsTags.None,
        relations.TryGetValue(name, out var list) ? Relations(list) : []);

    void Outside(TypeName type, TypeName next) {
        if (declared.Contains(type)) {
            return;
        }
        if (!relations.TryGetValue(type, out var list) || !list.Any(r => r.Kind == RelationKind.Base)) {
            Add(type, RelationKind.Base, next, []);
        }
    }

    void Add(TypeName from, RelationKind kind, TypeName target, IReadOnlyList<TypeName> args, Access? access = null, string? member = null) {
        if (HasNoRef(from) || HasNoRef(target) || args.Any(HasNoRef)) {
            return;
        }
        named.Add(from);
        named.Add(target);
        foreach (var arg in args) {
            named.Add(arg);
        }
        if (!relations.TryGetValue(from, out var list)) {
            relations[from] = list = [];
        }
        list.Add(new Pending(kind, target, args, access, member));
    }

    sealed record Pending(RelationKind Kind, TypeName Target, IReadOnlyList<TypeName> Args, Access? Access, string? Member);
}
