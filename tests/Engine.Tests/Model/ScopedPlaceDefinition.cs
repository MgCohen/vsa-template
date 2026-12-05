namespace CheckModel.Tests;

using Umpire.Architecture;
using Umpire.Architecture.Blocks;
using Definition = Umpire.Architecture.Definition;

public sealed class ScopedPlaceDefinition : Definition {
    protected override void Define(Part root, Part kernel) {
        root.AddGroup<Shelf>().Add<Item>();
        root.AddGroup<Crate>().Add<Item>();
    }

    public sealed record Shelf : Block {
        public override string Folder => "Shelves";

        protected override void Rules(RuleBook rules) {
            rules.Type<ObsoleteAttribute>().OnlyIn<Item>();
        }
    }

    public sealed record Crate : Concept;

    public sealed record Item : Concept;
}
