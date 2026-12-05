namespace Umpire.CheckModel;

using Api = Umpire.Architecture;

public sealed class DataResolve {
    const string AppConcept = "Umpire.Architecture.Blocks.App";
    const string ObjectType = "System.Object";

    readonly DefinitionData data;
    readonly IConceptChains chains;
    readonly List<TypeName> noFacts = [];
    readonly Dictionary<string, IReadOnlyList<string>> bases = new(StringComparer.Ordinal);
    readonly List<DataNode> nodes = [];
    readonly Api.PartOptions architecture;

    DataResolve(DefinitionData data, IConceptChains chains) {
        this.data = data;
        this.chains = chains;
        architecture = ModifierOptions.Read(data.Modifiers).Over(Api.PartOptions.BuiltIn);
    }

    public static DataResolution Of(DefinitionData data, IConceptChains chains) => new DataResolve(data, chains).Resolve();

    DataResolution Resolve() {
        var byId = new Dictionary<string, DataNode>(StringComparer.Ordinal);
        var given = new Dictionary<string, Api.PartOptions>(StringComparer.Ordinal);
        foreach (var row in data.Parts) {
            var cut = row.Id.LastIndexOf(DataPart.Separator);
            var parent = cut < 0 ? null : byId[row.Id.Substring(0, cut)];
            var own = ModifierOptions.Read(row.Modifiers);
            var handed = parent is null ? new Api.PartOptions() : given[parent.Row.Id];
            given[row.Id] = own.Given(handed);
            var concept = Type(row.Concept);
            var node = new DataNode(row, nodes.Count, parent, concept, BasesOf(concept), OptionsOf(row, own.Over(handed)));
            byId[row.Id] = node;
            nodes.Add(node);
        }
        var uses = new DataUses(nodes);
        var counts = new DataCounts(nodes, this);
        var definition = new Definition(
            Definition.CurrentFormat,
            data.NameType.FullName,
            data.FolderAliases,
            [.. nodes.Where(n => n.Parent is null).Select(PartOf)],
            [.. new[] { uses.SameConcept() }.OfType<UseRule>().Concat(data.Rules.Where(r => r.Verb is UseVerb).Select(r => Use(uses, r)))],
            [.. data.Rules.Select(counts.Of).OfType<CountRule>().Concat(counts.Required())],
            Matches(),
            [.. data.Rules.Where(r => r.Verb is AreVerb).Select(Trait)],
            [],
            null,
            data.KernelName);
        return new DataResolution(definition, [.. noFacts.Distinct()], bases);
    }

    internal TypeName Type(int index) => data.Types[index].TypeName;

    internal IReadOnlyList<RuleEntry> Entries(Selection selection) => [.. selection.Entries.Select(entry => new RuleEntry(
        Type(entry.Type),
        [.. selection.Filters.Concat(entry.Filters).Select(Filter)],
        ModifierOptions.Read(entry.Modifiers).Access is { } access ? access == Api.Access.Internal ? Access.Internal : Access.Public : null,
        ModifierOptions.Read(entry.Modifiers).Depth is { } depth ? depth == Api.Depth.Self ? Depth.Self : Depth.WithChildren : null,
        ModifierOptions.Read(entry.Modifiers).Boundary is { } boundary
            ? boundary == Api.Boundary.Open ? Boundary.Open : Boundary.Closed
            : null))];

    internal IReadOnlyList<DataNode> Subjects(IReadOnlyList<RuleEntry> entries) => [.. entries
        .SelectMany(e => nodes.Where(p => p.Is(e.Concept) && !p.IsExternal && DataUses.PassesFilters(p, e))).Distinct()];

    internal TypeName? CountedType(int index) => Type(index) is { FullName: ObjectType } ? null : Type(index);

    RuleFilter Filter(IFilter filter) => new(filter switch {
        InFilter pair => pair.IsOther ? FilterKind.InOther : FilterKind.InSame,
        UnderFilter { IsNot: true } => FilterKind.Outside,
        _ => FilterKind.Under,
    }, Type(filter.Concept));

    IReadOnlyList<string> BasesOf(TypeName concept) {
        if (bases.TryGetValue(concept.FullName, out var known)) {
            return known;
        }
        var chain = chains.BasesOf(concept);
        if (chain is null) {
            noFacts.Add(concept);
        }
        IReadOnlyList<string> found = chain ?? [concept.FullName];
        bases[concept.FullName] = found;
        return found;
    }

    Api.PartOptions OptionsOf(DataPart row, Api.PartOptions part) {
        var concept = ModifierOptions.Read(data.Types[row.Concept].Modifiers);
        return part.Over(concept).Over(architecture);
    }

    UseRule Use(DataUses uses, DataRule rule) {
        var verb = (UseVerb)rule.Verb;
        return uses.Rule(Entries(rule.Selection), verb.Permission, Entries(verb.Selection));
    }

    TraitRule Trait(DataRule rule) {
        var entries = Entries(rule.Selection);
        return new TraitRule(entries, [.. Subjects(entries).Select(n => n.Position)], ((TraitTag)((AreVerb)rule.Verb).Trait).ToTrait());
    }

    IReadOnlyList<MatchRule> Matches() => [.. nodes
        .SelectMany(node => node.Row.Matches.Select(match => new PlacedMatch(node, match)))
        .GroupBy(m => $"{m.Node.Concept}|{m.Match.IsReverse}|{m.Match.Concept}|{GroupOf(m.Match)}")
        .Select(g => Match([.. g]))];

    MatchRule Match(IReadOnlyList<PlacedMatch> placed) {
        var match = placed[0].Match;
        var taken = Type(match.Concept);
        var group = GroupOf(match);
        return new MatchRule(
            [.. placed.Select(p => p.Node.Concept).Distinct().Select(concept => new RuleEntry(concept, []))],
            [.. placed.Select(p => p.Node.Position).Distinct()],
            taken,
            [.. nodes.Where(n => n.InFamily(taken)).Select(n => n.Position)],
            group is { } own ? [.. nodes.Where(n => n.Is(own)).Select(n => n.Position)] : [],
            group,
            match.IsReverse);
    }

    TypeName? GroupOf(MatchVerb match) => match.Filters.OfType<InFilter>().LastOrDefault() is { } filter ? Type(filter.Concept) : null;

    PartDefinition PartOf(DataNode node) {
        var row = node.Row;
        var options = node.Options;
        return new PartDefinition(
            node.Concept,
            node.IsGroup,
            row.Has(PartTag.BlockPlace),
            row.Has(PartTag.KernelRoot),
            row.Has(PartTag.Block),
            node.Is(new TypeName(AppConcept, "")),
            new PartOptions(
                options.DefaultPermission == Api.Permission.Allow ? Permission.Allow : Permission.Deny,
                options.Boundary == Api.Boundary.Open ? Boundary.Open : Boundary.Closed,
                options.UseSameConcept!.Value,
                options.Depth == Api.Depth.Self ? Depth.Self : Depth.WithChildren,
                options.Access == Api.Access.Internal ? Access.Internal : Access.Public,
                options.Required!.Value),
            [.. row.Types.Select(Type)],
            [.. node.Children.Select(PartOf)],
            row.Folder,
            row.Assembly,
            row.NamePattern is { } name ? NameRule(node, name) : null,
            row.TakenBy is { } takenBy ? Type(takenBy) : null);
    }

    NameRule NameRule(DataNode node, NamePattern name) {
        var group = name.Group is { } concept ? Type(concept) : null;
        var part = !name.AfterGroup ? null
            : group is null ? node.Groups.Count > 0 ? node.Groups[0] : null : node.Groups.FirstOrDefault(g => g.Is(group));
        return new NameRule(name.Start, name.End, name.AfterGroup, group, part?.Position);
    }

    sealed record PlacedMatch(DataNode Node, MatchVerb Match);
}
