namespace Umpire.Messages.Handlers;

using Umpire.Messages.Contracts;

sealed record ScopeRun(
    Pipeline Pipeline,
    object Message,
    IReadOnlyList<RouteHandler> Handlers) {
    internal Task<Envelope> RunInAsync(Bus target) =>
        target.InOwnContext(() => Pipeline.RunAsync(
            Message, target.Services, CancellationToken.None, Handlers, []));
}
