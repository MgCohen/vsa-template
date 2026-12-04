namespace Spike.Alpha.Definition;

using Spike.Bravo.Definition;
using Umpire.Architecture;
using static Spike.Alpha.Definition.AlphaParts;

public class AlphaDefinition : Definition {
    protected override void Configure(DefinitionConfig config) => config.Defaults.DefaultPermission = Permission.Deny;

    protected override void Define(Part root, Part kernel) {
        root.Add<A1>().And<Zulu>();
        root.Add<A2>().Add<Store>();
        root.AddGroup<BravoDefinition.Plugin>();
    }

    protected override void Rules(RuleBook rules) {
        rules.For<A2>().Uses<A1>().And<Store>();
        rules.For<A1>().Uses<Zulu>().And<BravoDefinition.B1>();
        rules.For<BravoDefinition.Plugin>().Uses<A1>().And<Zulu>();
    }
}
