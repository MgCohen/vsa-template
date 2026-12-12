namespace Umpire.Kernels;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public class LocalHost : AppHost {
    readonly object gate = new();
    readonly ManualResetEventSlim noSends = new(initialState: true);
    IServiceScope? scope;
    HandledMessages? handled;
    int sends;

    // The provider of the one app scope: the scope that SendAsync and the events use. Null before Start and after
    // Dispose. Only a host subclass sees it, for example to resolve a binder of the app scope.
    protected IServiceProvider? AppScope {
        get {
            lock (gate) {
                return scope?.ServiceProvider;
            }
        }
    }

    public override void Dispose() {
        IServiceScope? ended;
        lock (gate) {
            ended = scope;
            scope = null;
        }
        ended?.ServiceProvider.GetService<Bus>()?.CancelPosts();
        if (!HostWork.IsCurrent) {
            noSends.Wait();
        }
        ended?.Dispose();
        base.Dispose();
    }

    public async Task<Result<TResponse>> SendAsync<TResponse>(IMessage<TResponse> message, CancellationToken ct = default) {
        if (message is null) {
            throw new ArgumentNullException(nameof(message));
        }
        var provider = Begin(message.GetType());
        try {
            HostWork.MarkCurrentFlow();
            return await provider.GetRequiredService<Bus>().Publish(message, ct).ConfigureAwait(false);
        } finally {
            End();
        }
    }

    protected override void Start(IServiceProvider services, AppStop stop) {
        var started = services.CreateScope();
        if (started.ServiceProvider.GetService<ScopeContext>() is { } scopeContext) {
            scopeContext.Context = SynchronizationContext.Current;
        }
        started.ServiceProvider.JoinRouter();
        lock (gate) {
            scope = started;
            handled = services.GetRequiredService<HandledMessages>();
        }
    }

    IServiceProvider Begin(Type message) {
        lock (gate) {
            var provider = scope?.ServiceProvider ?? throw NotRunning();
            if (!typeof(IRequest).IsAssignableFrom(message) || !handled!.Contains(message)) {
                throw new InvalidOperationException(
                    $"{GetType().Name} does not expose {message.FullName}. A host exposes only requests: "
                    + "send a request that has a request handler in a module of the app.");
            }
            sends++;
            noSends.Reset();
            return provider;
        }
    }

    InvalidOperationException NotRunning() =>
        new($"{GetType().Name} does not run. Run the app with this host before Send.");

    void End() {
        lock (gate) {
            sends--;
            if (sends == 0) {
                noSends.Set();
            }
        }
    }
}
