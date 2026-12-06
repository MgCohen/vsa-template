namespace Umpire.CheckModel;

public sealed record CheckInput(Architecture Model, Trust Trust, IFileState Files);
