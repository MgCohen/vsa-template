namespace Model.Infrastructure;

using Facts.Infrastructure;
using Umpire.CheckModel;
using BlockFolders = Umpire.Architecture.BlockFolders;

public sealed class BlockFolderPort(IFactSource<BlockFolderQuery, BlockFolders> source) : IBlockFolders {
    public BlockFolders Read(string block, IReadOnlyList<string> patterns) =>
        source.Read(new BlockFolderQuery(block, patterns));
}
