namespace Umpire.CheckModel;

sealed class FactsWriter {
    const string CompilerName = "<";

    readonly ProjectFacts facts;
    readonly Dictionary<TypeName, List<Pending>> relations = [];
    readonly HashSet<TypeName> local = [];
    readonly Dictionary<TypeName, List<string>> paths = [];
    readonly Dictionary<TypeName, IReadOnlyList<ITypeTag>> tags = [];
    readonly HashSet<TypeName> named = [];
    readonly HashSet<TypeName> declared;

    FactsWriter(ProjectFacts facts) {
        this.facts = facts;
        declared = [.. facts.Files.SelectMany(f => f.Types.Select(t => t.Name))];
    }

    public static string Write(ProjectFacts facts) => JsonWriter.Write(new FactsWriter(facts).Document());

    FactsDocument Document() {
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
        var index = new Dictionary<TypeName, int>();
        for (var i = 0; i < order.Count; i++) {
            index[order[i]] = i;
        }
        return new FactsDocument(
            ProjectFacts.CurrentFormat, facts.ProjectFile, facts.NotCompiled,
            [.. facts.Files.Where(f => !f.IsGenerated && f.Types.Count == 0).Select(f => f.Path).Distinct().OrderBy(p => p, StringComparer.Ordinal)],
            [.. order.Select(name => Entry(name, index))]);
    }

    FactsEntry Entry(TypeName name, Dictionary<TypeName, int> index) => new(
        local.Contains(name),
        name.FullName,
        name.Assembly,
        paths.TryGetValue(name, out var files) ? [.. files.Distinct(StringComparer.Ordinal).OrderBy(f => f, StringComparer.Ordinal)] : [],
        tags.TryGetValue(name, out var found) ? found : [],
        relations.TryGetValue(name, out var list) ? Relations(list, index) : []);

    static IReadOnlyList<FactsRelation> Relations(List<Pending> list, Dictionary<TypeName, int> index) {
        var kept = list.Where(r => r.Type != FactsRelation.Use || !list.Any(o => o.Type != FactsRelation.Use && o.Target == r.Target));
        return [.. kept
            .Select(r => new FactsRelation(r.Type, index[r.Target], [.. r.Args.Select(a => index[a])], r.Access, r.Member))
            .Distinct(new RelationEquality())
            .OrderBy(r => Order(r.Type)).ThenBy(r => r.Target).ThenBy(r => r.Access, StringComparer.Ordinal)
            .ThenBy(r => r.Member, StringComparer.Ordinal).ThenBy(r => string.Join(",", r.Args), StringComparer.Ordinal)];
    }

    static int Order(string type) {
        for (var i = 0; i < FactsRelation.Order.Count; i++) {
            if (FactsRelation.Order[i] == type) {
                return i;
            }
        }
        return FactsRelation.Order.Count;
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
            Add(name, FactsRelation.Base, direct.Types[0], [.. Args(direct, content), .. Rest(content, attached)]);
        } else if (chain.Count > 0) {
            Add(name, FactsRelation.Base, chain[0], Rest(content, attached));
        }
        for (var i = 0; i + 1 < chain.Count; i++) {
            Outside(chain[i], chain[i + 1]);
        }
        foreach (var shape in content.AllInterfaces.Where(i => i.Types.Count > 0)) {
            Add(name, FactsRelation.Implements, shape.Types[0], Args(shape, content));
        }
        foreach (var attribute in placed.SelectMany(p => p.Type.Content.Attributes)) {
            Add(name, attribute.Member is null ? FactsRelation.Attribute : FactsRelation.MemberAttribute, attribute.Type, [], member: attribute.Member);
            for (var i = 1; i + 1 < attribute.Bases.Count; i++) {
                Outside(attribute.Bases[i], attribute.Bases[i + 1]);
            }
            if (attribute.Bases.Count > 1) {
                Outside(attribute.Type, attribute.Bases[1]);
            }
        }
        foreach (var member in placed.SelectMany(p => p.Type.Content.Members).Where(m => IsExposed(m, name))) {
            var access = member.Access is MemberAccess.Public or MemberAccess.Protected or MemberAccess.ProtectedInternal
                ? FactsRelation.Public
                : FactsRelation.Internal;
            foreach (var target in (member.Type?.Types ?? []).Concat(member.Parameters.SelectMany(p => p.Type.Types))) {
                Add(name, FactsRelation.Expose, target, [], access, member.Display);
            }
        }
        foreach (var reference in placed.Where(p => !p.File.IsGenerated).SelectMany(p => p.Type.References)) {
            Add(name, FactsRelation.Use, reference.Target, []);
        }
        foreach (var argument in content.BaseArguments) {
            Add(name, FactsRelation.Use, argument, []);
        }
    }

    static bool IsCompilerMade(TypeName name) => name.FullName.IndexOf(CompilerName, StringComparison.Ordinal) >= 0;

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
        if (!relations.TryGetValue(type, out var list) || !list.Any(r => r.Type == FactsRelation.Base)) {
            Add(type, FactsRelation.Base, next, []);
        }
    }

    void Add(TypeName from, string type, TypeName target, IReadOnlyList<TypeName> args, string? access = null, string? member = null) {
        if (IsCompilerMade(from) || IsCompilerMade(target) || args.Any(IsCompilerMade)) {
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
        list.Add(new Pending(type, target, args, access, member));
    }

    sealed record Placed(FileFacts File, TypeFacts Type);

    sealed record Pending(string Type, TypeName Target, IReadOnlyList<TypeName> Args, string? Access, string? Member);

    sealed class RelationEquality : IEqualityComparer<FactsRelation> {
        public bool Equals(FactsRelation? x, FactsRelation? y) => x is not null && y is not null
            && x.Type == y.Type && x.Target == y.Target && x.Access == y.Access && x.Member == y.Member && x.Args.SequenceEqual(y.Args);

        public int GetHashCode(FactsRelation obj) => obj.Type.GetHashCode() ^ obj.Target;
    }
}
