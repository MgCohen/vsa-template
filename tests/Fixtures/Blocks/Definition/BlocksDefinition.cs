namespace Blocks.Host;

using Umpire.Architecture;
using Umpire.Vsa.Definition;

public sealed class BlocksDefinition : VsaDefinition {
    protected override void Define(Part root, Part kernel) {
        root.AddBlock<ToolPlace>();
        root.AddBlock<LibPlace>();
    }
}
