namespace Umpire.Messages.Handlers;

sealed record RouteHandler(Type Message, Type Handler) {
    internal object? Instance { get; init; }

    internal object Key => Instance ?? Handler;
}
