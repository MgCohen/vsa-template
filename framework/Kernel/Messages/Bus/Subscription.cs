namespace Umpire.Messages.Handlers;

sealed class Subscription(Type handler, object? instance) {
    internal Type Handler { get; } = handler;

    internal object? Instance { get; } = instance;
}
