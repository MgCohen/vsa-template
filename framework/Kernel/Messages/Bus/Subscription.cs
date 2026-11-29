namespace Umpire.Messages.Handlers;

sealed class Subscription {
    Subscription(Type handler, object? instance) {
        Handler = handler;
        Instance = instance;
    }

    internal Type Handler { get; }

    internal object? Instance { get; }

    internal static Subscription Of(Type handler, object? instance) {
        if (handler.IsAbstract || handler.ContainsGenericParameters) {
            throw new ArgumentException(
                $"{handler.FullName} is abstract or open, so the bus cannot make it. Subscribe a concrete handler.");
        }
        MessageTypes.OfHandler(handler);
        return new Subscription(handler, instance);
    }
}
