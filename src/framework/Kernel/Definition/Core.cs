namespace Umpire.Kernels.Blocks;

using Umpire.Architecture;
using KernelBlock = Umpire.Architecture.Blocks.Kernel;

public sealed record Core : KernelBlock {
    public override string Folder => "framework/Kernel";

    protected override void Define(Part part) {
        part.Add<KernelParts.App>().And<KernelParts.Kernels>().And<Hosts>().And<KernelParts.Operations>().And<KernelParts.Messages>()
            .And<KernelParts.Modules>().And<KernelParts.Scan>().And<KernelParts.Factories>().And<KernelParts.Services>()
            .And<KernelParts.Utility>().And<KernelParts.Paths>().And<KernelParts.Analyzers>().And<KernelParts.Markers>();
    }
}
