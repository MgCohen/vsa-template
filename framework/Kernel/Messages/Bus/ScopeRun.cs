namespace Umpire.Messages.Handlers;

sealed record ScopeRun(
    Pipeline Pipeline,
    object Message,
    Func<Bus, IReadOnlyList<RouteHandler>> HandlersOf,
    IReadOnlyList<string> CloseFailures);
