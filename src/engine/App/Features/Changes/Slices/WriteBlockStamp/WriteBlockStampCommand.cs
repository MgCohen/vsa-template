namespace Changes.Slices.WriteBlockStamp;

using Changes.Domain.Shared;
using Facts.Domain.Shared;
using Umpire.Vsa.Contracts.Commands;

public sealed record WriteBlockStampCommand(BlockEntry Block, StampInputs Inputs) : ICommand<StampResult>;
