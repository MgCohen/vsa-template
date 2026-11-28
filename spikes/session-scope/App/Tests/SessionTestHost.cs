namespace SessionNotes.Tests;

using Microsoft.Extensions.DependencyInjection;
using SessionNotes.Features.Notebook.Presenters;
using SessionNotes.Plugins.Sessions.Infrastructure;
using Umpire.Kernels;

sealed class SessionTestHost : LocalHost {
    IServiceProvider? root;

    public IServiceProvider Root => root ?? throw new InvalidOperationException("The host is not running.");

    public override void Start(IServiceProvider services, AppStop stop) {
        root = services;
        base.Start(services, stop);
    }

    public FakeCircuit Open(int maxDelayMs = 0) => new(Root.CreateAsyncScope(), maxDelayMs);
}

sealed class FakeCircuit : IAsyncDisposable {
    readonly AsyncServiceScope scope;
    readonly SemaphoreSlim turn = new(1, 1);
    readonly Random random = new(7);
    int inside;

    public FakeCircuit(AsyncServiceScope scope, int maxDelayMs) {
        this.scope = scope;
        Session = scope.ServiceProvider.GetRequiredService<Session>();
        Session.Kind = "fake-circuit";
        Session.UseDispatcher(async work => {
            await turn.WaitAsync();
            try {
                if (Interlocked.Increment(ref inside) > 1) {
                    Overlaps++;
                }
                if (maxDelayMs > 0) {
                    await Task.Delay(random.Next(maxDelayMs));
                }
                await work();
            } finally {
                Interlocked.Decrement(ref inside);
                turn.Release();
            }
        });
    }

    public Session Session { get; }

    public int Overlaps { get; private set; }

    public NotebookPresenter Notebook => scope.ServiceProvider.GetRequiredService<NotebookPresenter>();

    public SessionTally Tally => scope.ServiceProvider.GetRequiredService<SessionTally>();

    public ValueTask DisposeAsync() => scope.DisposeAsync();
}
