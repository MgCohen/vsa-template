namespace CheckModel.Tests;

using Umpire.CheckModel;

sealed class SampleData {
    readonly Definition definition;
    readonly List<PartDefinition> parts = [];
    readonly List<string> ids = [];
    readonly Dictionary<TypeName, int> types = [];

    SampleData(Definition definition) {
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

    public static DefinitionData Of(Definition definition) => new SampleData(definition).Make();

    public static IEnumerable<TypeName> Concepts(DefinitionData data) =>
        data.Parts.Select(p => data.Types[p.Concept].TypeName).Distinct();

    DefinitionData Make() => new(
        DefinitionData.CurrentVersion, types[new TypeName(definition.Name, "Sample.Definition")],
        definition.Kernel is { } kernel ? types.Keys.ToList().FindIndex(t => t.FullName == kernel) : null, OptionTags.Set(),
        [.. types.Keys.Select(t => new DataType(t.FullName, t.Assembly, OptionTags.Set()))],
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
        OptionTags.Set(
            [
                part.IsGroup ? new DataTag.Group() : null, part.IsBlock ? new DataTag.Block() : null,
                part.IsBlockPlace ? new DataTag.BlockPlace() : null, part.IsKernelRoot ? new DataTag.KernelRoot() : null,
            ],
            Options(part.Options),
            Required(position)),
        [.. part.Types.Select(t => types[t])],
        [.. definition.Matches.Where(m => m.Parts.Contains(position)).Select(Match)],
        part.Folder,
        part.External is null ? null : DataPart.External,
        part.External,
        part.Name is { } name ? new NamePattern(name.Start, name.End, name.OfAGroup, name.Group is { } g ? types[g] : null) : null,
        part.TakenBy is { } takenBy ? types[takenBy] : null);

    static IEnumerable<DataTag> Options(PartOptions options) => [
        options.DefaultPermission == Permission.Allow ? DataTag.Use.Allow : DataTag.Use.Deny,
        options.Boundary == Boundary.Open ? DataTag.Boundary.Open : DataTag.Boundary.Closed,
        options.UseSameConcept ? DataTag.SameConcept.Yes : DataTag.SameConcept.No,
        options.Depth == Depth.Self ? DataTag.Depth.Self : DataTag.Depth.WithChildren,
        options.Access == Access.Internal ? DataTag.Access.Internal : DataTag.Access.Public,
        options.Required ? DataTag.Required.Yes : DataTag.Required.No,
    ];

    static DataTag? DepthOf(Depth? depth) => depth is { } set ? set == Depth.Self ? DataTag.Depth.Self : DataTag.Depth.WithChildren : null;

    IEnumerable<DataTag> Required(int position) => definition.Counts
        .Where(c => c.IsRequired && c.Counted.Parts.Contains(position) && c.Counted.Type is not null)
        .Select(c => new DataTag.RequiredType(types[c.Counted.Type!]));

    MatchVerb Match(MatchRule match) => new(
        MatchVerb.Match, types[match.Taken], OptionTags.Set([match.IsReverse ? new DataTag.Reverse() : null]),
        match.Group is { } group ? [new InFilter(InFilter.In, types[group], OptionTags.Set())] : []);

    Selection Select(IReadOnlyList<RuleEntry> entries) => new([.. entries.Select(e => new SelectionEntry(
        types[e.Concept],
        OptionTags.Set([
            DepthOf(e.Depth),
            e.Access is { } access ? access == Access.Internal ? DataTag.Access.Internal : DataTag.Access.Public : null,
            e.Boundary is { } boundary ? boundary == Boundary.Open ? DataTag.Boundary.Open : DataTag.Boundary.Closed : null,
        ]),
        [.. e.Filters.Select(Filter)]))], []);

    IFilter Filter(RuleFilter filter) => filter.Kind switch {
        FilterKind.Under => new UnderFilter(UnderFilter.Under, types[filter.Concept]),
        FilterKind.InSame => new InFilter(InFilter.In, types[filter.Concept], OptionTags.Set()),
        _ => new InFilter(InFilter.In, types[filter.Concept], OptionTags.Set([new DataTag.Other()])),
    };

    DataRule Use(UseRule rule) => new(Select(rule.From), new UseVerb(
        UseVerb.Use, Select(rule.To), OptionTags.Set([rule.Permission == Permission.Deny ? DataTag.Use.Deny : null])));

    DataRule Count(CountRule count) {
        IReadOnlyList<ILimit> limits = count.Min is { } min && min == count.Max
            ? [new Limit(Limit.Exactly, min)]
            : [.. new[] { count.Min is { } low ? new Limit(Limit.AtLeast, low) : null, count.Max is { } high ? new Limit(Limit.AtMost, high) : null }
                .OfType<Limit>()];
        var oneKind = count.OneKind ? new DataTag.OneKind() : null;
        return new DataRule(Select(count.Subjects), count.Counted.Concept is { } concept
            ? new CountVerb(CountVerb.Count, types[concept], OptionTags.Set([DepthOf(count.Counted.Depth), oneKind]), limits)
            : new CountTypesVerb(CountTypesVerb.CountTypes, types[count.Counted.Type ?? Object], OptionTags.Set([oneKind]), limits));
    }

    DataRule Trait(TraitRule rule) => new(Select(rule.Subjects), new AreVerb(AreVerb.Are, TraitTag.From(rule.Condition)));
}
