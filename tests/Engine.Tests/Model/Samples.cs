namespace CheckModel.Tests;

using Umpire.CheckModel;

static class Samples {
    public static readonly PartOptions Deny = new(Permission.Deny, Boundary.Open, false, Depth.WithChildren, Access.Public, false);
    public static readonly TypeName Ui = Concept("Ui");
    public static readonly TypeName Data = Concept("Data");

    public static DefinitionData LayersData => new(
        DefinitionData.CurrentVersion, 0, null, [],
        [new DataType("Layers", "Sample.Definition", []), new DataType(Data.FullName, Data.Assembly, []), new DataType(Ui.FullName, Ui.Assembly, [])],
        [],
        [Row(2, "Ui"), Row(1, "Data")],
        [new DataRule(Select(2), new UseVerb(UseVerb.Use, Select(1), []))]);

    public static Definition Layers => new(
        Definition.CurrentFormat, "Layers", [], [Part(Ui, "Ui"), Part(Data, "Data")],
        [new UseRule(false, [Entry(Ui)], Permission.Allow, [Entry(Data)])], [], [], []);

    public static IReadOnlyList<Part> Parts(Definition definition) => PartTree.Of(SampleData.Of(definition), new SelfChains()).Parts;

    public static TypeName Concept(string name) => new($"Sample.Definition.{name}", "Sample.Definition");

    public static TypeName Name(string name) => new($"Sample.{name}", "Sample");

    public static RuleEntry Entry(TypeName concept) => new(concept, []);

    public static DataPart Row(int concept, string folder) => new(concept, folder, [], [], [], [], folder);

    public static Selection Select(int concept) => new([new SelectionEntry(concept, [], [])], []);

    public static PartDefinition Part(TypeName concept, string folder, params PartDefinition[] children) =>
        new(concept, false, false, false, false, false, Deny, [], children, folder);

    public static TypeFacts Type(string name, params ReferenceFact[] references) => new(
        Name(name), new TypeLocation("Sample", 3, 14),
        new TypeContent(
            TypeKind.Class, MemberAccess.Public, false, false, true, false, false, false, false, [], [], [], [Name(name)], [], [], [], []),
        references);

    public static ReferenceFact Use(string name, int line) => new(Name(name), ReferenceKind.Create, line, 9, "Run()", ".ctor");

    public static FileFacts File(string path, params TypeFacts[] types) => new(path, false, types);
}
