namespace Umpire.Kernels;

using Umpire.Architecture;

public abstract class Definition<TKernel> : Definition where TKernel : Kernel {
    protected override void Configure(DefinitionConfig config) => config.Roots.Add<Blocks.Core>();
}
