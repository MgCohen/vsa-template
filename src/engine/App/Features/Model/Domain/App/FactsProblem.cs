namespace Umpire.CheckModel;

public sealed record FactsProblem(string Project, string File, string Reason, bool IsLibrary = false);
