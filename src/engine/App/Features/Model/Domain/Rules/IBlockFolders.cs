namespace Umpire.CheckModel;

using BlockFolders = Umpire.Architecture.BlockFolders;

public interface IBlockFolders {
    BlockFolders Read(string block, IReadOnlyList<string> patterns);
}
