namespace Umpire.CheckModel;

public sealed record NamePattern(string Start, string End, bool AfterGroup, int? Group);
