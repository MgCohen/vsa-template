namespace Umpire.CheckModel;

public sealed record CheckScope(Architecture App, IReadOnlyList<AppType> Types);
