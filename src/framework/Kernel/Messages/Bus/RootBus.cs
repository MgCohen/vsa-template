namespace Umpire.Messages.Handlers;

sealed class RootBus(Pipelines hub) {
    internal IDisposable Subscribe<THandler>() where THandler : class => hub.Subscribe(Subscription.Of(typeof(THandler), null));

    internal IDisposable Subscribe(object handler) =>
        hub.Subscribe(Subscription.Of((handler ?? throw new ArgumentNullException(nameof(handler))).GetType(), handler));
}
