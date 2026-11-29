namespace Umpire.Messages.Handlers;

using Umpire.Messages.Contracts;

sealed record ScopeRun(
    Pipeline Pipeline,
    object Message,
    Func<Bus, IReadOnlyList<RouteHandler>> HandlersOf,
    IReadOnlyList<string> CloseFailures) {
    internal Task<Envelope> RunInAsync(Bus target) =>
        target.InOwnContext(() => Pipeline.RunAsync(
            Message, target.Services, CancellationToken.None, HandlersOf(target), [], CloseFailures));
}
