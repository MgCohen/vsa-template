namespace Umpire.Kernels;

using Umpire.Architecture;

sealed class KernelDefinition : Definition {
    protected override void Configure(DefinitionConfig config) {
        config.Defaults.DefaultPermission = Permission.Allow;
    }

    protected override void Define(Part root, Part kernel) {
        root.Add<Blocks.Core>().InParentFolder();
    }
}
