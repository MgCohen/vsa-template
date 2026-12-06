namespace Umpire.CheckModel;

public static class Parts {
    public const string AppConcept = "Umpire.Architecture.Blocks.App";

    public static IReadOnlyList<TypeName> NoFacts(DefinitionData data, IConceptChains chains) => [.. data.Parts
        .Select(row => data.Types[row.Concept].TypeName).Distinct().Where(concept => chains.BasesOf(concept) is null)];

    public static IReadOnlyList<Part> Of(DefinitionData data, IConceptChains chains) {
        var all = new List<Part>();
        var byId = new Dictionary<string, Part>(StringComparer.Ordinal);
        foreach (var row in data.Parts) {
            var cut = row.Id.LastIndexOf(DataPart.Separator);
            var parent = cut < 0 ? null : byId[row.Id.Substring(0, cut)];
            var concept = data.Types[row.Concept].TypeName;
            var part = new Part(
                row,
                all.Count,
                parent,
                concept,
                chains.BasesOf(concept) ?? [],
                [.. row.Types.Select(t => data.Types[t].TypeName)],
                row.TakenBy is { } taker ? data.Types[taker].TypeName : null);
            byId[row.Id] = part;
            all.Add(part);
        }
        return all;
    }
}
