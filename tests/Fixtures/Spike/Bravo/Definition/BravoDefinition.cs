namespace Spike.Bravo.Definition;

using Umpire.Architecture;
using Umpire.Architecture.Blocks;
using Definition = Umpire.Architecture.Definition;

public sealed class BravoDefinition : Definition {
    protected override void Configure(DefinitionConfig config) => config.Defaults.DefaultPermission = Permission.Deny;

    protected override void Define(Part root, Part kernel) {
        root.Add<B1>().And<Zulu>();
        root.AddGroup<Plugin>();
    }

    protected override void Rules(RuleBook rules) {
        rules.For<Plugin>().Uses<Zulu>();
    }

    public sealed record B1 : Concept;

    public sealed record Plugin : Block {
        public override string Folder => "Plugins";

        public override IReadOnlyList<Type>? OwnedBy => [];

        protected override void Define(Part part) => part.Add<B1>();
    }
}
