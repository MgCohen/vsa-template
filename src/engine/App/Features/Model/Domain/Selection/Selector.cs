namespace Umpire.CheckModel;

using Api = Umpire.Architecture;

public sealed class Selector {
    readonly IReadOnlyList<TypeName> types;
    readonly IReadOnlyDictionary<string, IReadOnlyList<string>> bases;
    readonly Dictionary<string, List<Part>> byConcept = new(StringComparer.Ordinal);
    readonly Map map;
    readonly RuleText text;

    public Selector(
        DefinitionData data, IReadOnlyList<Part> parts, IReadOnlyDictionary<string, IReadOnlyList<string>> bases, Map map) {
        Data = data;
        this.bases = bases;
        this.map = map;
        text = new RuleText(data);
        types = [.. data.Types.Select(type => type.TypeName)];
        foreach (var part in parts) {
            foreach (var name in BasesOf(part.Concept)) {
                if (!byConcept.TryGetValue(name, out var list)) {
                    byConcept[name] = list = [];
                }
                list.Add(part);
            }
        }
    }

    public DefinitionData Data { get; }

    public TypeName Type(int index) => types[index];

    public IReadOnlyList<LoadedRule> Rules() => [.. Data.Rules.Select((rule, index) => rule.Verb switch {
        UseVerb use => Loaded(index, rule, SelectMode.Reach, use.Selection),
        OnlyInVerb onlyIn => Loaded(index, rule, SelectMode.Match, onlyIn.Selection),
        _ => Loaded(index, rule, SelectMode.Match, null),
    })];

    public Subjects Of(Selection selection, SelectMode mode) =>
        new([.. selection.Entries.Select(entry => Of(entry, selection.Filters, mode))], map);

    public DataPart RowOf(Part part) => Data.Parts[part.Position];

    public bool Is(Part part, TypeName concept) => BasesOf(part.Concept).Contains(concept.FullName);

    SubjectEntry Of(SelectionEntry entry, IReadOnlyList<IFilter> shared, SelectMode mode) {
        var type = types[entry.Type];
        var filters = shared.Concat(entry.Filters).ToList();
        var pairs = filters.OfType<IPairFilter>().Distinct().ToList();
        if (!byConcept.TryGetValue(type.FullName, out var matched)) {
            return new SubjectEntry([], [type], pairs);
        }
        var unders = filters.OfType<UnderFilter>().ToList();
        var depth = ModifierOptions.Read(entry.Modifiers).Depth;
        var found = mode == SelectMode.Reach
            ? matched.SelectMany(part => Expand(part, depth))
            : matched.Where(part => !part.IsExternal);
        return new SubjectEntry([.. found.Where(part => unders.All(filter => Passes(part, filter))).Distinct()], [], pairs);
    }

    static IEnumerable<Part> Expand(Part part, Api.Depth? depth) =>
        (depth is { } own ? own == Api.Depth.Self : part.Options.Depth == Depth.Self) ? [part] : Walk(part);

    static IEnumerable<Part> Walk(Part part) => new[] { part }.Concat(part.Children.SelectMany(Walk));

    LoadedRule Loaded(int index, DataRule rule, SelectMode mode, Selection? targets) =>
        new(index, Of(rule.Selection, mode), rule.Verb, targets is null ? null : Of(targets, mode), text.Of(rule));

    bool Passes(Part part, UnderFilter filter) => filter.IsNot != Under(part, types[filter.Concept]);

    bool Under(Part part, TypeName concept) => part.Ancestry.Any(ancestor => Is(ancestor, concept));

    IEnumerable<string> BasesOf(TypeName concept) =>
        bases.TryGetValue(concept.FullName, out var known) ? known.Append(concept.FullName) : [concept.FullName];
}
