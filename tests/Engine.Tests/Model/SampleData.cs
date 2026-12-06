namespace CheckModel.Tests;

using Umpire.CheckModel;
using Api = Umpire.Architecture;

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
            .Concat(parts.SelectMany(p => p.Types.Prepend(p.Concept)))
            .Concat(definition.Uses.SelectMany(u => u.From.Concat(u.To))
                .Concat(definition.Traits.SelectMany(t => t.Subjects))
                .Select(e => e.Concept))
            .Distinct()
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .ThenBy(t => t.Assembly, StringComparer.Ordinal)
            .ToList();
        for (var i = 0; i < all.Count; i++) {
            types[all[i]] = i;
        }
    }

    public static DefinitionData Of(SampleDefinition definition) => new SampleData(definition).Make();

    public static IEnumerable<TypeName> Concepts(DefinitionData data) =>
        data.Parts.Select(p => data.Types[p.Concept].TypeName).Distinct();

    static IEnumerable<Api.Tag> Options(PartOptions options) =>
        [
            options.DefaultPermission, options.Boundary, options.SameConcept,
            options.Depth, options.Access, options.Presence,
        ];

    DefinitionData Make() => new(
        DefinitionData.CurrentVersion, types[new TypeName(definition.Name, "Sample.Definition")], null, OptionTags.Set(),
        [.. types.Keys.Select(t => new DataType(t.FullName, t.Assembly, OptionTags.Set()))],
        definition.FolderAliases,
        [.. parts.Select((p, i) => Row(p, i))],
        [.. definition.Uses.Select(Use).Concat(definition.Traits.Select(Trait))]);

    void Walk(PartDefinition part, string parent) {
        var id = parent + part.Concept.Display;
        for (var n = 2; ids.Contains(id); n++) {
            id = $"{parent}{part.Concept.Display}#{n}";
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
        OptionTags.Set(Options(part.Options)),
        [.. part.Types.Select(t => types[t])],
        [],
        part.Folder,
        part.External is null ? null : DataPart.External,
        part.External);

    Selection Select(IReadOnlyList<RuleEntry> entries) =>
        new([.. entries.Select(e => new SelectionEntry(types[e.Concept], OptionTags.Set(), []))], []);

    DataRule Use(UseRule rule) => new(Select(rule.From), new UseVerb(
        UseVerb.Use,
        Select(rule.To),
        OptionTags.Set([rule.Permission == Api.Permission.Deny ? rule.Permission : null])));

    DataRule Trait(TraitRule rule) => new(Select(rule.Subjects), new AreVerb(AreVerb.Are, rule.Condition));
}
