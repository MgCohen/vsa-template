namespace Umpire.Kernels.Blocks;

using Umpire.Architecture;
using Umpire.Architecture.Blocks;
using Definition = Umpire.Architecture.Definition;

public record Pack : Block {
    protected override void Rules(RuleBook rules) => rules.For<Pack>().HasTypes<Definition>().AtLeast(1);
}
