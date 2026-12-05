namespace Umpire.CheckModel.Export;

using Api = Umpire.Architecture;

public sealed class DefinitionExport {
    const string KernelDefinition = "Umpire.Kernels.Definition`1";

    readonly Api.ResolvedDefinition resolved;
    readonly Dictionary<Type, int> types = [];
    readonly Dictionary<Api.Part, string> ids = [];

    DefinitionExport(Api.ResolvedDefinition resolved) {
        this.resolved = resolved;
    }

    public static DefinitionData Of(Api.ResolvedDefinition resolved) => new DefinitionExport(resolved).Make();

    public static Type? KernelOf(Type type) {
        for (var current = type; current is not null; current = current.BaseType) {
            if (current.IsGenericType && current.GetGenericTypeDefinition().FullName == KernelDefinition) {
                return current.GetGenericArguments()[0];
            }
        }
        return null;
    }

    static IReadOnlyList<ILimit> Limits(Api.Count count) => count.Min is { } min && min == count.Max
        ? [new Limit(Limit.Exactly, min)]
        : [.. new[] { count.Min is { } low ? new Limit(Limit.AtLeast, low) : null, count.Max is { } high ? new Limit(Limit.AtMost, high) : null }
            .OfType<Limit>()];

    static IReadOnlyList<IModifier> OneKind(Api.Count count) => count.OneKind ? [new Modifier(Modifier.OneKind)] : [];

    DefinitionData Make() {
        var compiled = resolved.Compiled;
        var parts = resolved.Root.Walk().Skip(1).ToList();
        var kernel = KernelOf(resolved.Definition.GetType());
        Collect(parts, kernel);
        var rows = parts.Select(Row).ToList();
        var rules = compiled.Book.Statements.Select(Statement);
        return new DefinitionData(
            DefinitionData.CurrentVersion,
            types[resolved.Definition.GetType()],
            kernel is null ? null : types[kernel],
            ModifierOptions.Of(resolved.Config.Defaults),
            [.. types.Keys.OrderBy(t => types[t]).Select(TypeRow)],
            [.. resolved.Config.FolderAliases.Select(alias => new FolderAlias(alias.Folder, alias.As))],
            rows,
            [.. rules]);
    }

    void Collect(IReadOnlyList<Api.Part> parts, Type? kernel) {
        var book = resolved.Compiled.Book;
        var all = new HashSet<Type> { resolved.Definition.GetType() };
        if (kernel is not null) {
            all.Add(kernel);
        }
        foreach (var part in parts) {
            all.Add(part.Concept!.GetType());
            all.UnionWith(part.Types);
            all.UnionWith(part.Matches.SelectMany(m => new[] { m.Taken, m.Group }).OfType<Type>());
            all.UnionWith(new[] { part.TakenByType, part.NamePattern?.Group }.OfType<Type>());
        }
        var entries = book.Rules.SelectMany(r => r.From.Concat(r.Targets)).Concat(book.Counts.SelectMany(c => c.Subjects))
            .Concat(book.Traits.SelectMany(t => t.Subjects)).Concat(book.Places.SelectMany(p => p.Places));
        foreach (var entry in entries) {
            all.Add(entry.Target);
            all.UnionWith(entry.Filters.Select(f => f.Target));
        }
        all.UnionWith(book.Counts.Select(c => c.Counted));
        all.UnionWith(book.Places.Select(p => p.Type));
        var order = all.OrderBy(t => t.FullName, StringComparer.Ordinal).ThenBy(Assembly, StringComparer.Ordinal).ToList();
        for (var i = 0; i < order.Count; i++) {
            types[order[i]] = i;
        }
    }

    static string Assembly(Type type) => type.Assembly.GetName().Name!;

    DataType TypeRow(Type type) {
        var concept = resolved.Parts.FirstOrDefault(p => p.Concept!.GetType() == type);
        return new DataType(type.FullName!, Assembly(type), concept is null ? [] : ModifierOptions.Of(concept.ConceptOptions));
    }

    DataPart Row(Api.Part part) {
        var id = IdOf(part);
        return new DataPart(
            types[part.Concept!.GetType()],
            id,
            Tags(part),
            [.. ModifierOptions.Of(part.OwnOptions), .. part.RequiredAtCallSite.Select(Required)],
            [.. part.Types.Select(t => types[t])],
            [.. part.Matches.Select(Match)],
            part.Folder,
            part.IsExternal ? DataPart.External : null,
            part.Assembly,
            part.NamePattern is { } name
                ? new NamePattern(name.Start, name.End, name.OfAGroup, name.Group is { } group ? types[group] : null)
                : null,
            part.TakenByType is { } takenBy ? types[takenBy] : null);
    }

    string IdOf(Api.Part part) {
        var own = part.IsGroup ? $"{{{part.Name}}}" : part.Name;
        var parent = part.Parent is { } above && ids.TryGetValue(above, out var found) ? found + DataPart.Separator : "";
        var id = parent + own;
        for (var n = 2; ids.ContainsValue(id); n++) {
            id = $"{parent}{own}#{n}";
        }
        ids[part] = id;
        return id;
    }

    static IReadOnlyList<IPartTag> Tags(Api.Part part) => [.. new[] {
        part.IsGroup ? PartTag.Group : null,
        part.Concept is Api.Blocks.Block ? PartTag.Block : null,
        part.IsBlockPlace ? PartTag.BlockPlace : null,
        part.IsKernelRoot ? PartTag.KernelRoot : null,
    }.OfType<string>().Select(tag => new PartTag(tag))];

    IModifier Required(KeyValuePair<Type, bool> required) =>
        new TypeRequired(required.Value ? TypeRequired.Required : TypeRequired.NotRequired, types[required.Key]);

    MatchVerb Match(Api.Match match) => new(
        MatchVerb.Match, types[match.Taken], match.IsReverse ? [new Modifier(Modifier.Reverse)] : [],
        match.Group is { } group ? [new InFilter(InFilter.In, types[group], [])] : []);

    Selection Selection(IReadOnlyList<Api.Entry> entries) {
        var shared = entries.Count > 0 && entries.All(e => e.Filters.SequenceEqual(entries[0].Filters));
        return new Selection(
            [.. entries.Select(e => new SelectionEntry(
                types[e.Target], ModifierOptions.Of(e.Tags), shared ? [] : Filters(e.Filters)))],
            shared ? Filters(entries[0].Filters) : []);
    }

    IReadOnlyList<IFilter> Filters(IEnumerable<Api.Filter> filters) => [.. filters.Select(Filter)];

    IFilter Filter(Api.Filter filter) => filter.Kind switch {
        Api.FilterKind.Under => new UnderFilter(UnderFilter.Under, types[filter.Target], []),
        Api.FilterKind.Outside => new UnderFilter(UnderFilter.Under, types[filter.Target], [new Modifier(Modifier.Not)]),
        Api.FilterKind.InSame => new InFilter(InFilter.In, types[filter.Target], []),
        _ => new InFilter(InFilter.In, types[filter.Target], [new Modifier(Modifier.Other)]),
    };

    DataRule Statement(Api.IStatement statement) => statement switch {
        Api.Rule rule => Use(rule),
        Api.Count count => Count(count),
        Api.TraitRule trait => Trait(trait),
        Api.PlaceLimit place => OnlyIn(place),
        _ => throw new NotSupportedException(
            $"The rule statement {statement.GetType().FullName} has no form as data. Add a verb for it to DefinitionExport."),
    };

    DataRule OnlyIn(Api.PlaceLimit place) => new(
        new Selection([new SelectionEntry(types[place.Type], [], [])], []),
        new OnlyInVerb(OnlyInVerb.OnlyIn, Selection(place.Places)));

    DataRule Use(Api.Rule rule) => new(
        Selection(rule.From),
        new UseVerb(UseVerb.Use, Selection(rule.Targets), rule.Permission == Api.Permission.Deny ? [new Modifier(Modifier.Deny)] : []));

    DataRule Count(Api.Count count) => new(
        Selection(count.Subjects),
        count.Types
            ? new CountTypesVerb(CountTypesVerb.CountTypes, types[count.Counted], OneKind(count), Limits(count))
            : new CountVerb(CountVerb.Count, types[count.Counted],
                [.. ModifierOptions.Of(count.Depth, null, null), .. OneKind(count)], Limits(count)));

    DataRule Trait(Api.TraitRule rule) => new(
        Selection(rule.Subjects),
        new AreVerb(AreVerb.Are, TraitTag.From(TraitExport.Of(rule.Condition))));
}
