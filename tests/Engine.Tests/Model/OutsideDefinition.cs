namespace CheckModel.Tests;

using Umpire.Architecture;
using Definition = Umpire.Architecture.Definition;

public sealed class OutsideDefinition : Definition {
    protected override void Configure(DefinitionConfig config) {
        config.Defaults.Boundary = Boundary.Closed;
    }

    protected override void Define(Part root, Part kernel) {
        root.AddGroup<Shelf>(Boundary.Open & Depth.WithChildren).Add<Item>().Add<Note>();
        root.AddGroup<Crate>().Add<Item>();
        root.Add<Note>();
    }

    protected override void Rules(RuleBook rules) {
        rules.For<Item>().Outside<Shelf>().Uses<Note>();
        rules.For<Note>().Uses<Item>().Outside<Crate>();
        rules.For<Item>().Outside<Shelf>().Has<Note>().AtMost(5);
        rules.For<Note>().Outside<Shelf>().Are(Trait.Record);
    }

    public sealed record Shelf : Concept;

    public sealed record Crate : Concept;

    public sealed record Item : Concept;

    public sealed record Note : Concept;
}
