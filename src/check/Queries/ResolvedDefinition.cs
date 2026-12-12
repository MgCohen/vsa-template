namespace Umpire.Architecture;

public sealed class ResolvedDefinition {
    readonly IReadOnlyList<Part> externalParts;
    readonly IReadOnlyDictionary<Part, PartOptions> partOptions;
    readonly IReadOnlyList<TraitStatement> traits;
    readonly IReadOnlyList<PlaceStatement> places;

    public ResolvedDefinition(Definition definition) {
        var compiled = new Compiler(definition);
        Definition = definition;
        Compiled = compiled;
        Config = compiled.Config;
        Options = compiled.Options;
        Root = compiled.Root;
        Parts = compiled.Parts;
        UseRules = compiled.UseRules;
        partOptions = compiled.OptionsByPart;
        traits = compiled.Traits;
        places = compiled.Places;
        externalParts = [.. Parts.Where(p => p.IsExternal)];
    }

    public Definition Definition { get; }
    public DefinitionConfig Config { get; }
    public PartOptions Options { get; }
    public Part Root { get; }
    public IReadOnlyList<Part> Parts { get; }
    public IReadOnlyList<PartRule> UseRules { get; }
    internal Compiler Compiled { get; }

    public PartOptions OptionsOf(Part part) => partOptions.TryGetValue(part, out var options) ? options : Options;

    public Part? ExternalPart(string assembly) => ExternalPart(assembly, "");

    public Part? ExternalPart(string assembly, string externalTypeFullName) {
        var space = NamespaceOf(externalTypeFullName);
        return externalParts
            .Where(p => IsUnder(assembly, p.Assembly!) || IsUnder(space, p.Assembly!))
            .OrderByDescending(p => p.Assembly!.Length)
            .FirstOrDefault();
    }

    public Bindings Place(IReadOnlyList<SourceType> types, string blockFolder) => Place(types, blockFolder, []);

    public Bindings Place(IReadOnlyList<SourceType> types, string blockFolder, IReadOnlyList<string> innerBlocks) =>
        Place(types, blockFolder, innerBlocks, []);

    public Bindings Place(
        IReadOnlyList<SourceType> types, string blockFolder, IReadOnlyList<string> innerBlocks,
        IReadOnlyList<FolderAlias> folderAliases) =>
        Place(types, new Lineage(types.Select(t => t.Type)), blockFolder, innerBlocks, folderAliases);

    public Bindings Place(
        IReadOnlyList<SourceType> types, Lineage lineage, string blockFolder, IReadOnlyList<string> innerBlocks,
        IReadOnlyList<FolderAlias> folderAliases) =>
        PartOf.Bind(this, types, lineage, blockFolder, innerBlocks, folderAliases);

    public Decision DecisionFor(Binding from, Binding to) => DecisionFor(from.Part, from.Values, to.Part, to.Values);

    public Decision DecisionFor(Part from, IReadOnlyDictionary<string, string> fromValues, Part to, IReadOnlyDictionary<string, string> toValues) =>
        new(ActingRule(from, fromValues, to, toValues), OptionsOf(to).DefaultPermission!);

    public PartRule? ActingRule(Part from, IReadOnlyDictionary<string, string> fromValues, Part to, IReadOnlyDictionary<string, string> toValues) =>
        UseRules.LastOrDefault(rule => rule.From == from && rule.To == to && rule.Condition.Holds(fromValues, toValues));

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822", Justification = "Each answer of the rules is a member of the resolved definition.")]
    public IReadOnlyList<ContentResult> Names(Bindings bindings) => ContentCheck.Names(bindings);

    public IReadOnlyList<ContentResult> Traits(Bindings bindings) => ContentCheck.Traits(traits, bindings);

    public IReadOnlyList<ContentResult> Places(Bindings bindings) => ContentCheck.Places(places, bindings);

    static bool IsUnder(string name, string external) =>
        name == external || name.StartsWith(external + ".", StringComparison.Ordinal);

    static string NamespaceOf(string typeFullName) {
        var outer = typeFullName.Split('+')[0];
        var dot = outer.LastIndexOf('.');
        return dot < 0 ? "" : outer.Substring(0, dot);
    }
}
