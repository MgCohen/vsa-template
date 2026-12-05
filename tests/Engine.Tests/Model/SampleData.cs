namespace CheckModel.Tests;

using Umpire.CheckModel;

sealed class SampleData {
    readonly SampleDefinition definition;
    readonly List<PartDefinition> parts = [];
    readonly List<string> ids = [];
    readonly Dictionary<TypeName, int> types = [];

    SampleData(SampleDefinition definition) {
        this.definition = definition;
        foreach (var part in definition.Parts) {
            Walk(part, "");
        }
        var all = new[] { new TypeName(definition.Name, "Sample.Definition") }
            .Concat(parts.SelectMany(p => new[] { p.Concept, p.TakenBy, p.Name?.Group }.Concat(p.Types)).OfType<TypeName>())
            .Concat(definition.Uses.SelectMany(u => u.From.Concat(u.To)).Concat(definition.Counts.SelectMany(c => c.Subjects))
                .Concat(definition.Traits.SelectMany(t => t.Subjects)).SelectMany(e => e.Filters.Select(f => f.Concept).Append(e.Concept)))
            .Concat(definition.Counts.SelectMany(c => new[] { c.Counted.Concept, c.Counted.Type ?? Object }).OfType<TypeName>())
            .Concat(definition.Matches.SelectMany(m => new[] { m.Taken, m.Group }).OfType<TypeName>())
            .Distinct().OrderBy(t => t.FullName, StringComparer.Ordinal).ThenBy(t => t.Assembly, StringComparer.Ordinal).ToList();
        for (var i = 0; i < all.Count; i++) {
            types[all[i]] = i;
        }
    }

    public static TypeName Object { get; } = new("System.Object", "System.Private.CoreLib");

    public static DefinitionData Of(SampleDefinition definition) => new SampleData(definition).Make();

    public static IEnumerable<TypeName> Concepts(DefinitionData data) =>
        data.Parts.Select(p => data.Types[p.Concept].TypeName).Distinct();

    DefinitionData Make() => new(
        DefinitionData.CurrentVersion, types[new TypeName(definition.Name, "Sample.Definition")],
        definition.Kernel is { } kernel ? types.Keys.ToList().FindIndex(t => t.FullName == kernel) : null, [],
        [.. types.Keys.Select(t => new DataType(t.FullName, t.Assembly, []))],
        definition.FolderAliases,
        [.. parts.Select((p, i) => Row(p, i))],
        [.. definition.Uses.Where(u => !u.IsSameConcept).Select(Use)
            .Concat(definition.Counts.Where(c => !c.IsRequired).Select(Count))
            .Concat(definition.Traits.Select(Trait))]);

    void Walk(PartDefinition part, string parent) {
        var own = part.IsGroup ? $"{{{part.Concept.Display}}}" : part.Concept.Display;
        var id = parent + own;
        for (var n = 2; ids.Contains(id); n++) {
            id = $"{parent}{own}#{n}";
        }
        parts.Add(part);
        ids.Add(id);
        foreach (var child in part.Children) {
            Walk(child, id + DataPart.Separator);
        }
    }

    DataPart Row(PartDefinition part, int position) => new(
        types[part.Concept],
        ids[position],
        [.. new[] {
            part.IsGroup ? PartTag.Group : null, part.IsBlock ? PartTag.Block : null,
            part.IsBlockPlace ? PartTag.BlockPlace : null, part.IsKernelRoot ? PartTag.KernelRoot : null,
        }.OfType<string>().Select(t => new PartTag(t))],
        [.. Modifiers(part.Options), .. Required(position)],
        [.. part.Types.Select(t => types[t])],
        [.. definition.Matches.Where(m => m.Parts.Contains(position)).Select(Match)],
        part.Folder,
        part.External is null ? null : DataPart.External,
        part.External,
        part.Name is { } name ? new NamePattern(name.Start, name.End, name.OfAGroup, name.Group is { } g ? types[g] : null) : null,
        part.TakenBy is { } takenBy ? types[takenBy] : null);

    static IEnumerable<IModifier> Modifiers(PartOptions options) => new[] {
        options.DefaultPermission == Permission.Allow ? Modifier.Allow : Modifier.Deny,
        options.Boundary == Boundary.Open ? Modifier.Open : Modifier.Closed,
        options.UseSameConcept ? Modifier.SameConcept : Modifier.NoSameConcept,
        options.Depth == Depth.Self ? Modifier.Self : Modifier.WithChildren,
        options.Access == Access.Internal ? Modifier.Internal : Modifier.Public,
        options.Required ? Modifier.Required : Modifier.NotRequired,
    }.Select(word => new Modifier(word));

    IEnumerable<IModifier> Required(int position) => definition.Counts
        .Where(c => c.IsRequired && c.Counted.Parts.Contains(position) && c.Counted.Type is not null)
        .Select(c => new TypeRequired(TypeRequired.Required, types[c.Counted.Type!]));

    MatchVerb Match(MatchRule match) => new(
        MatchVerb.Match, types[match.Taken], match.IsReverse ? [new Modifier(Modifier.Reverse)] : [],
        match.Group is { } group ? [new InFilter(InFilter.In, types[group], [])] : []);

    Selection Select(IReadOnlyList<RuleEntry> entries) => new([.. entries.Select(e => new SelectionEntry(
        types[e.Concept],
        [.. new[] {
            e.Depth is { } depth ? depth == Depth.Self ? Modifier.Self : Modifier.WithChildren : null,
            e.Access is { } access ? access == Access.Internal ? Modifier.Internal : Modifier.Public : null,
            e.Boundary is { } boundary ? boundary == Boundary.Open ? Modifier.Open : Modifier.Closed : null,
        }.OfType<string>().Select(word => new Modifier(word))],
        [.. e.Filters.Select(Filter)]))], []);

    IFilter Filter(RuleFilter filter) => filter.Kind switch {
        FilterKind.Under => new UnderFilter(UnderFilter.Under, types[filter.Concept], []),
        FilterKind.Outside => new UnderFilter(UnderFilter.Under, types[filter.Concept], [new Modifier(Modifier.Not)]),
        FilterKind.InSame => new InFilter(InFilter.In, types[filter.Concept], []),
        _ => new InFilter(InFilter.In, types[filter.Concept], [new Modifier(Modifier.Other)]),
    };

    DataRule Use(UseRule rule) => new(Select(rule.From), new UseVerb(
        UseVerb.Use, Select(rule.To), rule.Permission == Permission.Deny ? [new Modifier(Modifier.Deny)] : []));

    DataRule Count(CountRule count) {
        IReadOnlyList<ILimit> limits = count.Min is { } min && min == count.Max
            ? [new Limit(Limit.Exactly, min)]
            : [.. new[] { count.Min is { } low ? new Limit(Limit.AtLeast, low) : null, count.Max is { } high ? new Limit(Limit.AtMost, high) : null }
                .OfType<Limit>()];
        IReadOnlyList<IModifier> oneKind = count.OneKind ? [new Modifier(Modifier.OneKind)] : [];
        return new DataRule(Select(count.Subjects), count.Counted.Concept is { } concept
            ? new CountVerb(CountVerb.Count, types[concept],
                [.. count.Counted.Depth is { } depth ? new[] { new Modifier(depth == Depth.Self ? Modifier.Self : Modifier.WithChildren) } : [], .. oneKind],
                limits)
            : new CountTypesVerb(CountTypesVerb.CountTypes, types[count.Counted.Type ?? Object], oneKind, limits));
    }

    DataRule Trait(TraitRule rule) => new(Select(rule.Subjects), new AreVerb(AreVerb.Are, TraitTag.From(rule.Condition)));
}
