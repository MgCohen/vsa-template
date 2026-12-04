namespace Model.Slices.SaveStamp;

using Umpire.CheckModel;
using Umpire.Vsa.Contracts.Commands;

public sealed record SaveStampCommand(string File, StampRecord Stamp) : ICommand<string>;
