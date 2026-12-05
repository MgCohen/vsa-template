namespace Umpire.CheckModel;

using Api = Umpire.Architecture;

public sealed class RuleText(DefinitionData data) {
    public string Of(DataRule rule) => rule.Verb switch {
        UseVerb use => $"{Of(rule.Selection)} {(use.Permission == Permission.Allow ? "uses" : "denies")} {Of(use.Selection)}",
        CountVerb count => $"{Of(rule.Selection)} has {Type(count.Concept).Display}{DepthOf(count.Modifiers)} {Limits(count.Limits, count.Modifiers)}",
        CountTypesVerb types => $"{Of(rule.Selection)} has {Counted(types.Of)} {Limits(types.Limits, types.Modifiers)}",
        AreVerb are => $"{Of(rule.Selection)} types are {((TraitTag)are.Trait).ToTrait()}",
        OnlyInVerb onlyIn => $"{string.Join(" and ", rule.Selection.Entries.Select(e => Type(e.Type).Name.Split('`')[0]))} is only in {Of(onlyIn.Selection)}",
        _ => Of(rule.Selection),
    };

    public string Of(Selection selection) => string.Join(" and ", selection.Entries.Select(entry => Entry(entry, selection.Filters)));

    public string Counted(int index) => Type(index) is { FullName: "System.Object" } ? "types" : $"types of {Type(index).Name}";

    public static string Limits(IReadOnlyList<ILimit> limits) {
        var min = limits.FirstOrDefault(l => l.Type is Limit.AtLeast or Limit.Exactly)?.Value;
        var max = limits.FirstOrDefault(l => l.Type is Limit.AtMost or Limit.Exactly)?.Value;
        return min is not null && min == max
            ? $"exactly {min}"
            : Joined(min is null ? "" : $"at least {min}", max is null ? "" : $"at most {max}");
    }

    static string Limits(IReadOnlyList<ILimit> limits, IReadOnlyList<IModifier> modifiers) =>
        Joined(Limits(limits), modifiers.Any(m => m.Type == Modifier.OneKind) ? "of one kind" : "");

    static string Joined(params string[] texts) => string.Join(", ", texts.Where(text => text.Length > 0));

    static string DepthOf(IReadOnlyList<IModifier> modifiers) => ModifierOptions.Read(modifiers).Depth is { } depth
        ? depth == Api.Depth.Self ? "(Self)" : "(WithChildren)"
        : "";

    TypeName Type(int index) => data.Types[index].TypeName;

    string Entry(SelectionEntry entry, IReadOnlyList<IFilter> shared) {
        var options = ModifierOptions.Read(entry.Modifiers);
        var words = new[] {
            options.Access is { } access ? access == Api.Access.Internal ? "Internal" : "Public" : null,
            options.Depth is { } depth ? depth == Api.Depth.Self ? "Self" : "WithChildren" : null,
            options.Boundary is { } boundary ? boundary == Api.Boundary.Open ? "Open" : "Closed" : null,
        }.OfType<string>().ToList();
        var named = words.Count == 0 ? Type(entry.Type).Display : $"{Type(entry.Type).Display}({string.Join(", ", words)})";
        return string.Join(" ", new[] { named }.Concat(shared.Concat(entry.Filters).Select(Filter)));
    }

    string Filter(IFilter filter) => $"{filter switch {
        InFilter pair => pair.IsOther ? FilterKind.InOther : FilterKind.InSame,
        UnderFilter { IsNot: true } => FilterKind.Outside,
        _ => FilterKind.Under,
    }}<{Type(filter.Concept).Display}>";
}
