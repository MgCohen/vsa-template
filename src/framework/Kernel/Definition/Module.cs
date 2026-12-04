namespace Umpire.Kernels.Blocks;

using Umpire.Architecture;
using Umpire.Architecture.Blocks;

public record Module : Component {
    protected override void Define(Part part) => part.Add<Settings>().InParentFolder().TakenBy<Kernels.Module>();

    protected override void Rules(RuleBook rules) {
        rules.For<Module>(Depth.Self).HasTypes<Kernels.Module>().Exactly(1);
        rules.For<Module>(Depth.Self).HasTypes<object>().AtMost(1);
    }

    public record Settings : Concept;
}
