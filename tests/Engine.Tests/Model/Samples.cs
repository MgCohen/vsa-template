namespace CheckModel.Tests;

using Umpire.CheckModel;
using Api = Umpire.Architecture;

static class Samples {
    public static readonly PartOptions Deny = new(
        Api.Permission.Deny, Api.Boundary.Open, Api.SameConcept.Ignores, Api.Depth.WithChildren, Api.Access.Public, Api.Presence.Optional);
    public static readonly TypeName Ui = Concept("Ui");
    public static readonly TypeName Data = Concept("Data");

    public static DefinitionData LayersData => new(
        DefinitionData.CurrentVersion, 0, null, OptionTags.Set(),
        [
            new DataType("Layers", "Sample.Definition", OptionTags.Set()),
            new DataType(Data.FullName, Data.Assembly, OptionTags.Set()),
            new DataType(Ui.FullName, Ui.Assembly, OptionTags.Set()),
        ],
        [],
        [Row(2, "Ui"), Row(1, "Data")],
        [new DataRule(Select(2), new UseVerb(UseVerb.Use, Select(1), OptionTags.Set()))]);

    public static SampleDefinition Layers => new(
        "Layers",
        [],
        [Part(Ui, "Ui"), Part(Data, "Data")],
        [new UseRule([Entry(Ui)], Api.Permission.Allow, [Entry(Data)])],
        []);

    public static TypeName Concept(string name) => new($"Sample.Definition.{name}", "Sample.Definition");

    public static TypeName Name(string name) => new($"Sample.{name}", "Sample");

    public static Umpire.Architecture.TypeRef Ref(string name) => new($"Sample.{name}", "Sample");

    public static RuleEntry Entry(TypeName concept) => new(concept);

    public static TraitRule Static(TypeName concept) => new([Entry(concept)], Api.TagTerm.Of<Api.TypeTag.Static>());

    public static DataPart Row(int concept, string folder) => new(concept, folder, OptionTags.Set(), [], [], folder);

    public static Selection Select(int concept) => new([new SelectionEntry(concept, OptionTags.Set(), [])], []);

    public static PartDefinition Part(TypeName concept, string folder, params PartDefinition[] children) =>
        new(concept, Deny, [], children, folder);

    public static SampleType Type(string name, params TypeName[] uses) => new(Name(name), uses);

    public static TypeName Use(string name) => Name(name);

    public static SampleFile File(string path, params SampleType[] types) => new(path, false, types);

    public static ProjectFacts Rows(string project, IReadOnlyList<SampleFile> files, IReadOnlyList<string>? unplaced = null) {
        var rows = new FactsRows(project);
        foreach (var file in files) {
            var placed = new FileFacts(file.Path, file.IsGenerated);
            foreach (var type in file.Types) {
                rows.Local(type.Name, Tags(type.Mutable), placed);
                rows.Bases(type.Name, type.Base is { } direct ? [direct] : null, [type.Name], [], []);
                foreach (var use in type.Uses) {
                    rows.Use(type.Name, use, placed);
                }
            }
        }
        foreach (var name in unplaced ?? []) {
            rows.Unplaced(name);
        }
        return rows.Facts(files.Select(f => new FileFacts(f.Path, f.IsGenerated, f.Types.Count > 0)));
    }

    public static Api.IReadOnlyTagSet<Api.TypeTag> Tags(params Api.TypeTag[] traits) {
        var tags = new Api.TagSet<Api.TypeTag>().Add(Api.TypeTag.Kind.Class).Add(Api.TypeTag.Visibility.Public);
        foreach (var trait in traits) {
            tags.Add(trait);
        }
        return tags.ToReadOnly();
    }

    static Api.IReadOnlyTagSet<Api.TypeTag> Tags(IReadOnlyList<string> mutable) => mutable.Count > 0
        ? Tags(new Api.TypeTag.Sealed(), new Api.TypeTag.Mutable([.. mutable]))
        : Tags(new Api.TypeTag.Sealed());
}
