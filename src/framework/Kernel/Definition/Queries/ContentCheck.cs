namespace Umpire.Architecture;

internal static class ContentCheck {
    public static IReadOnlyList<ContentResult> Names(Bindings bindings) => [.. Checked(bindings).Where(b => !b.Type.IsNested)
        .Where(b => b.Part.NamePattern is { } name && !name.Fits(b))
        .Select(b => new ContentResult($"{b.Part.Name} name {b.Part.NamePattern}", b,
            $"{b.Type.Ref.Name} is in {b.Where}, but the name of a {b.Part.Name} type {b.Part.NamePattern}. "
            + $"Rename it to {b.Part.NamePattern!.Fix(b)}, or move it."))];

    public static IReadOnlyList<ContentResult> Traits(IReadOnlyList<TraitStatement> statements, Bindings bindings) => [.. statements
        .SelectMany(statement => Traits(statement, statement.Trait.Terms, bindings))];

    static IEnumerable<ContentResult> Traits(TraitStatement statement, TraitTerm terms, Bindings bindings) => Checked(bindings)
        .Where(b => !b.Type.IsNested || terms.ReadsNestedTypes)
        .Where(b => statement.Subjects.Contains(b.Part) && !terms.Fits(b.Type.Type.Tags))
        .Select(b => new ContentResult(statement.Rule, b,
            $"{b.Type.Ref.Name} is in {b.Where}, but {terms.Miss(b.Type.Type.Tags)}, so it breaks the rule "
            + $"\"{statement.Rule}\". Change the type, or move it to another part."));

    public static IReadOnlyList<ContentResult> Places(IReadOnlyList<PlaceStatement> statements, Bindings bindings) => [.. statements
        .GroupBy(statement => statement.Type)
        .SelectMany(kept => Outside(kept.Key, [.. kept], bindings))];

    static IEnumerable<ContentResult> Outside(Type type, List<PlaceStatement> kept, Bindings bindings) {
        var places = kept.SelectMany(statement => statement.Places).Distinct().ToList();
        var rule = string.Join("; ", kept.Select(statement => statement.Rule));
        var names = string.Join(" or ", places.Select(p => p.Name).Distinct());
        var open = TypeText.OpenName(type);
        var isAttribute = typeof(Attribute).IsAssignableFrom(type);
        var shown = isAttribute ? $"[{TypeText.Of(type)}]" : TypeText.Of(type);
        return bindings.All
            .Where(b => !b.External && !b.Part.IsBlockPlace && !places.Contains(b.Part) && b.Type.Ref.FullName != open
                && (isAttribute ? Attributes(b.Type.Type).Contains(open) : Uses(bindings.Lineage, b.Type.Type, open)))
            .Select(b => new ContentResult(rule, b, isAttribute
                ? $"{b.Type.Ref.Name} in {b.Where} has {shown}, but the rule \"{rule}\" keeps it in {names}. "
                    + $"Move the code with {shown} to {names}, or remove the attribute."
                : $"{b.Type.Ref.Name} in {b.Where} uses {shown}, but the rule \"{rule}\" keeps it in {names}. "
                    + $"Move the code that uses {shown} to {names}, or remove the use."));
    }

    static bool Uses(Lineage lineage, ArchType type, string name) =>
        lineage.Is(type, name) || Attributes(type).Contains(name) || Targets(type, RelationKind.Use).Contains(name);

    static IEnumerable<string> Attributes(ArchType type) =>
        Targets(type, RelationKind.Attribute).Concat(Targets(type, RelationKind.MemberAttribute));

    static IEnumerable<string> Targets(ArchType type, RelationKind kind) =>
        type.Relations.Where(r => r.Kind == kind).Select(r => r.Target.FullName);

    static IEnumerable<Binding> Checked(Bindings bindings) =>
        bindings.All.Where(b => !b.External && !b.Part.IsBlockPlace && !b.FollowsUser);
}
