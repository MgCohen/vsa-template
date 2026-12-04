namespace Model.Slices.ReadStamp;

using Umpire.CheckModel;
using Umpire.Vsa.Contracts.Commands;

public sealed record ReadStampCommand(string Block, string? Definition, bool OnlyDefinition = false) : ICommand<StampState>;
