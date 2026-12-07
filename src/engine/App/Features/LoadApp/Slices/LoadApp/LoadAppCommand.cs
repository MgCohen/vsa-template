using Blocks.Domain.Shared;
using Facts.Domain.Shared;
using LoadApp.Domain.Shared;
using Operations.Contracts.Commands;

namespace LoadApp.Slices.LoadApp;

public sealed record LoadAppCommand(BlockTree Blocks, BinIndex Bin, string Skip, bool IsUsed = false)
    : JobOperation<AppInput> {
    public const int Group = 5;
}
