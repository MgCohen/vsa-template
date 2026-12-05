namespace Umpire.CheckModel;

using Api = Umpire.Architecture;

public sealed class PartTree {
    const string AppConcept = "Umpire.Architecture.Blocks.App";

    readonly DefinitionData data;
    readonly IConceptChains chains;
    readonly List<TypeName> noFacts = [];
    readonly Dictionary<string, IReadOnlyList<string>> bases = new(StringComparer.Ordinal);
    readonly List<Part> parts = [];
    readonly Api.PartOptions architecture;

    PartTree(DefinitionData data, IConceptChains chains) {
        this.data = data;
        this.chains = chains;
        architecture = ModifierOptions.Read(data.Modifiers).Over(Api.PartOptions.BuiltIn);
        var byId = new Dictionary<string, Part>(StringComparer.Ordinal);
        var given = new Dictionary<string, Api.PartOptions>(StringComparer.Ordinal);
        foreach (var row in data.Parts) {
            var cut = row.Id.LastIndexOf(DataPart.Separator);
            var parent = cut < 0 ? null : byId[row.Id.Substring(0, cut)];
            var own = ModifierOptions.Read(row.Modifiers);
            var handed = parent is null ? new Api.PartOptions() : given[IdOf(parent)];
            given[row.Id] = own.Given(handed);
            byId[row.Id] = Part.Add(Shape(row, parent, own.Over(handed)), parent, parts);
        }
    }

    public IReadOnlyList<Part> Parts => parts;

    public IReadOnlyList<TypeName> NoFacts => [.. noFacts.Distinct()];

    public IReadOnlyDictionary<string, IReadOnlyList<string>> Bases => bases;

    public static PartTree Of(DefinitionData data, IConceptChains chains) => new(data, chains);

    string IdOf(Part part) => data.Parts[part.Position].Id;

    PartShape Shape(DataPart row, Part? parent, Api.PartOptions own) {
        var concept = Type(row.Concept);
        var options = own.Over(ModifierOptions.Read(data.Types[row.Concept].Modifiers)).Over(architecture);
        var isGroup = row.Has(PartTag.Group);
        return new PartShape(
            concept,
            isGroup,
            row.Has(PartTag.BlockPlace),
            row.Has(PartTag.KernelRoot),
            row.Has(PartTag.Block),
            Is(concept, AppConcept),
            new PartOptions(
                options.DefaultPermission == Api.Permission.Allow ? Permission.Allow : Permission.Deny,
                options.Boundary == Api.Boundary.Open ? Boundary.Open : Boundary.Closed,
                options.UseSameConcept!.Value,
                options.Depth == Api.Depth.Self ? Depth.Self : Depth.WithChildren,
                options.Access == Api.Access.Internal ? Access.Internal : Access.Public,
                options.Required!.Value),
            [.. row.Types.Select(Type)],
            row.Folder,
            row.Assembly,
            row.NamePattern is { } name ? NameRule(name, isGroup ? concept : null, parent) : null,
            row.TakenBy is { } takenBy ? Type(takenBy) : null);
    }

    NameRule NameRule(NamePattern name, TypeName? self, Part? parent) {
        var group = name.Group is { } concept ? Type(concept) : null;
        IReadOnlyList<(TypeName Concept, int Position)> groups = [
            .. self is { } own ? new[] { (own, parts.Count) } : [],
            .. parent?.Groups.Select(g => (g.Concept, g.Position)) ?? []];
        int? position = !name.AfterGroup ? null
            : group is null ? groups.Count > 0 ? groups[0].Position : null
            : groups.Where(g => Is(g.Concept, group.FullName)).Select(g => (int?)g.Position).FirstOrDefault();
        return new NameRule(name.Start, name.End, name.AfterGroup, group, position);
    }

    TypeName Type(int index) => data.Types[index].TypeName;

    bool Is(TypeName concept, string other) => BasesOf(concept).Contains(other) || concept.FullName == other;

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
}
