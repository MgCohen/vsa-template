namespace Umpire.CheckModel;

public sealed record StoredNamePattern(string Start, string End, bool? AfterGroup = null, string? Group = null);
