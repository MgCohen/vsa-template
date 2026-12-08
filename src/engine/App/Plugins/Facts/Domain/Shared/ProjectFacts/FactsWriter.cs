namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed class FactsWriter {
    const string CompilerName = "<";

    readonly ProjectFacts facts;
    readonly Dictionary<TypeName, List<Pending>> relations = [];
    readonly HashSet<TypeName> local = [];
    readonly Dictionary<TypeName, List<string>> paths = [];
    readonly Dictionary<TypeName, IReadOnlyTagSet<TypeTag>> tags = [];
    readonly HashSet<TypeName> named = [];
    readonly HashSet<TypeName> declared;

    FactsWriter(ProjectFacts facts) {
        this.facts = facts;
        declared = [.. facts.Files.SelectMany(f => f.Types.Select(t => t.Name))];
    }

    public static FactsDocument Document(ProjectFacts facts, FactsId id) => new FactsWriter(facts).Make(id);

    FactsDocument Make(FactsId id) {
        var byName = facts.Files.SelectMany(file => file.Types.Where(type => !IsCompilerMade(type.Name)).Select(type => new Placed(file, type)))
            .GroupBy(p => p.Type.Name);
        foreach (var type in byName) {
            Local(type.Key, [.. type]);
        }
        foreach (var unplaced in facts.Unplaced.Select(u => new TypeName(u.Name, facts.Project)).Where(n => !local.Contains(n) && !IsCompilerMade(n))) {
            local.Add(unplaced);
            named.Add(unplaced);
        }
        var order = named.OrderBy(n => n.FullName, StringComparer.Ordinal).ThenBy(n => n.Assembly, StringComparer.Ordinal).ToList();
        return new FactsDocument(
            id, ProjectFacts.CurrentFormat, facts.ProjectFile, facts.NotCompiled,
            [.. facts.Files.Where(f => !f.IsGenerated && f.Types.Count == 0).Select(f => f.Path).Distinct().OrderBy(p => p, StringComparer.Ordinal)],
            [.. order.Select(Entry)]);
    }

    public static IReadOnlyList<Relation> Sorted(IEnumerable<Relation> relations) => [.. relations
        .Distinct(new RelationEquality())
        .OrderBy(r => r.Kind).ThenBy(r => r.Target.ToString(), StringComparer.Ordinal)
        .ThenBy(r => r.Access?.ToString(), StringComparer.Ordinal)
        .ThenBy(r => r.Member, StringComparer.Ordinal)
        .ThenBy(r => string.Join(",", r.Args.Select(a => a.ToString())), StringComparer.Ordinal)];

    static TypeRef RefOf(TypeName name) => new(name.FullName, name.Assembly);

    FactsEntry Entry(TypeName name) => new(
        RefOf(name),
        local.Contains(name),
        paths.TryGetValue(name, out var files) ? [.. files.Distinct(StringComparer.Ordinal).OrderBy(f => f, StringComparer.Ordinal)] : [],
        tags.TryGetValue(name, out var found) ? found : FactsTags.None,
        relations.TryGetValue(name, out var list) ? Relations(list) : []);

    static IReadOnlyList<Relation> Relations(List<Pending> list) {
        var kept = list.Where(r => r.Kind != RelationKind.Use || !list.Any(o => o.Kind != RelationKind.Use && o.Target == r.Target));
        return Sorted(kept.Select(r => new Relation(r.Kind, RefOf(r.Target), [.. r.Args.Select(RefOf)], r.Access, r.Member)));
    }

    void Local(TypeName name, IReadOnlyList<Placed> placed) {
        local.Add(name);
        named.Add(name);
        var content = placed[0].Type.Content;
        tags[name] = FactsTags.Of(content);
        paths[name] = [.. placed.Where(p => !p.File.IsGenerated).Select(p => p.File.Path)];
        var interfaces = new HashSet<TypeName>(content.AllInterfaces.Where(i => i.Types.Count > 0).Select(i => i.Types[0]));
        var chain = content.Bases.Skip(1).Where(b => !interfaces.Contains(b) && b != name).ToList();
        var attached = new HashSet<TypeName>(content.AllInterfaces.SelectMany(i => Args(i, content)));
        if (content.Base is { Types.Count: > 0 } direct) {
            attached.UnionWith(Args(direct, content));
            Add(name, RelationKind.Base, direct.Types[0], [.. Args(direct, content), .. Rest(content, attached)]);
        } else if (chain.Count > 0) {
            Add(name, RelationKind.Base, chain[0], Rest(content, attached));
        }
        for (var i = 0; i + 1 < chain.Count; i++) {
            Outside(chain[i], chain[i + 1]);
        }
        foreach (var shape in content.AllInterfaces.Where(i => i.Types.Count > 0)) {
            Add(name, RelationKind.Implements, shape.Types[0], Args(shape, content));
        }
        foreach (var attribute in placed.SelectMany(p => p.Type.Content.Attributes)) {
            Add(name, attribute.Member is null ? RelationKind.Attribute : RelationKind.MemberAttribute, attribute.Type, [], member: attribute.Member);
            for (var i = 1; i + 1 < attribute.Bases.Count; i++) {
                Outside(attribute.Bases[i], attribute.Bases[i + 1]);
            }
            if (attribute.Bases.Count > 1) {
                Outside(attribute.Type, attribute.Bases[1]);
            }
        }
        foreach (var member in placed.SelectMany(p => p.Type.Content.Members).Where(m => IsExposed(m, name))) {
            var access = member.Access is MemberAccess.Public or MemberAccess.Protected or MemberAccess.ProtectedInternal
                ? Umpire.Architecture.Access.Public
                : Umpire.Architecture.Access.Internal;
            foreach (var target in (member.Type?.Types ?? []).Concat(member.Parameters.SelectMany(p => p.Type.Types))) {
                Add(name, RelationKind.Expose, target, [], access, MemberText.Short(member.Display));
            }
        }
        foreach (var reference in placed.Where(p => !p.File.IsGenerated).SelectMany(p => p.Type.References)) {
            Add(name, RelationKind.Use, reference.Target, []);
        }
        foreach (var argument in content.BaseArguments) {
            Add(name, RelationKind.Use, argument, []);
        }
    }

    static bool IsCompilerMade(TypeName name) => name.FullName.IndexOf(CompilerName, StringComparison.Ordinal) >= 0;

    static bool HasNoRef(TypeName name) => IsCompilerMade(name) || name.Assembly.Length == 0;

    static bool IsExposed(MemberFact member, TypeName owner) =>
        !member.IsImplicit && !member.Name.StartsWith(CompilerName, StringComparison.Ordinal)
        && member.Implements.All(i => i.Assembly == owner.Assembly);

    static IReadOnlyList<TypeName> Args(TypeShape shape, TypeContent content) =>
        [.. shape.Types.Skip(1).Where(content.BaseArguments.Contains).Distinct()];

    static IReadOnlyList<TypeName> Rest(TypeContent content, HashSet<TypeName> attached) =>
        [.. content.BaseArguments.Where(a => !attached.Contains(a)).Distinct()];

    void Outside(TypeName type, TypeName next) {
        if (declared.Contains(type)) {
            return;
        }
        if (!relations.TryGetValue(type, out var list) || !list.Any(r => r.Kind == RelationKind.Base)) {
            Add(type, RelationKind.Base, next, []);
        }
    }

    void Add(TypeName from, RelationKind kind, TypeName target, IReadOnlyList<TypeName> args, Umpire.Architecture.Access? access = null, string? member = null) {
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

    sealed record Placed(FileFacts File, TypeFacts Type);

    sealed record Pending(RelationKind Kind, TypeName Target, IReadOnlyList<TypeName> Args, Umpire.Architecture.Access? Access, string? Member);

    sealed class RelationEquality : IEqualityComparer<Relation> {
        public bool Equals(Relation? x, Relation? y) => x is not null && y is not null
            && x.Kind == y.Kind && x.Target == y.Target && x.Access == y.Access && x.Member == y.Member && x.Args.SequenceEqual(y.Args);

        public int GetHashCode(Relation obj) => obj.Kind.GetHashCode() ^ obj.Target.GetHashCode();
    }
}
