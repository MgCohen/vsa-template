namespace Umpire.CheckModel.Arch;

public sealed record CheckInput(Architecture Model, Trust Trust, IFileState Files);
