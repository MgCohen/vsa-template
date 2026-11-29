namespace Umpire.Kernels;

using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umpire.Messages.Handlers;

public abstract class App : IApp {
    const int NoThread = -1;

    static readonly SynchronizationContext threadPoolWhenNoAppThread = new();

    readonly object gate = new();
    readonly ManualResetEventSlim stopped = new();
    readonly TaskCompletionSource<int> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    AppHost? host;
    IServiceProvider? services;
    ILogger? log;
    AppState state;
    bool started;
    bool starting;
    int startThread = NoThread;
    int stopThread = NoThread;
    SynchronizationContext? appThread;
    bool stopRequested;
    int exitCode;
    Exception? stopError;

    public abstract Kernel Kernel { get; }

    public AppState State {
        get {
            lock (gate) {
                return state;
            }
        }
    }

    public Task<int> Completion {
        get {
            lock (gate) {
                if (!started) {
                    throw NotStarted();
                }
            }
            return completion.Task;
        }
    }

    protected internal IServiceProvider? Services {
        get {
            lock (gate) {
                return services;
            }
        }
    }

    public TaskAwaiter<int> GetAwaiter() => Completion.GetAwaiter();

    public async ValueTask DisposeAsync() {
        lock (gate) {
            if (!started) {
                return;
            }
        }
        Stop();
        await completion.Task.ConfigureAwait(false);
    }

    public void Stop(int exitCode = 0) {
        var thread = Environment.CurrentManagedThreadId;
        bool inline;
        bool deferred;
        lock (gate) {
            if (!started || (state == AppState.Stopped && !starting) || stopThread == thread) {
                return;
            }
            inline = !starting && state == AppState.Running && OnAppThread();
            deferred = (starting && startThread == thread) || HostWork.IsCurrent;
            if (inline && !stopRequested) {
                this.exitCode = exitCode;
            }
        }
        if (inline) {
            StopNow();
            return;
        }
        OnRequest(exitCode);
        if (deferred) {
            return;
        }
        stopped.Wait();
        Exception? error;
        lock (gate) {
            error = stopError;
        }
        if (error is not null) {
            ExceptionDispatchInfo.Capture(error).Throw();
        }
    }

    internal void Start(AppHost runHost, IServiceProvider provider) {
        bool again;
        lock (gate) {
            again = started;
            started = true;
            if (!again) {
                starting = true;
                startThread = Environment.CurrentManagedThreadId;
                appThread = SynchronizationContext.Current;
            }
        }
        if (again) {
            runHost.Dispose();
            throw new InvalidOperationException($"{GetType().Name} already ran. Give a new app to each AppBuilder.");
        }
        try {
            Launch(runHost, provider);
        } catch (Exception e) {
            try {
                runHost.Dispose();
            } finally {
                EndFailedStart(e);
            }
            throw;
        }
        bool requested;
        lock (gate) {
            starting = false;
            startThread = NoThread;
            requested = stopRequested;
        }
        if (requested) {
            Dispatch();
        }
    }

    protected virtual void OnStart() {
    }

    protected virtual void OnStop() {
    }

    InvalidOperationException NotStarted() {
        var name = GetType().Name;
        return new InvalidOperationException(
            $"{name} does not run. Run it with AppBuilder<{name}>.WithHost(host).Run().");
    }

    void Launch(AppHost runHost, IServiceProvider provider) {
        MessageStart.Check(provider);
        var stop = provider.GetRequiredService<AppStop>();
        lock (gate) {
            host = runHost;
            services = provider;
            log = provider.GetService<ILoggerFactory>()?.CreateLogger(GetType());
        }
        stop.Listen(OnRequest);
        runHost.StartHost(provider, stop);
        lock (gate) {
            state = AppState.Running;
        }
        OnStart();
    }

    void EndFailedStart(Exception error) {
        lock (gate) {
            host = null;
            services = null;
            log = null;
            state = AppState.Stopped;
            starting = false;
            startThread = NoThread;
        }
        stopped.Set();
        completion.TrySetException(error);
        _ = completion.Task.Exception;
    }

    void OnRequest(int code) {
        lock (gate) {
            if (stopRequested || (state != AppState.Running && !starting)) {
                return;
            }
            stopRequested = true;
            exitCode = code;
            if (starting) {
                return;
            }
        }
        Dispatch();
    }

    void Dispatch() {
        SynchronizationContext? context;
        lock (gate) {
            context = appThread;
        }
        var target = context ?? threadPoolWhenNoAppThread;
        target.Post(_ => StopPosted(onThreadPool: context is null), null);
    }

    void StopPosted(bool onThreadPool) {
        try {
            StopNow(logErrors: onThreadPool);
        } catch when (onThreadPool) {
        }
    }

    void StopNow(bool logErrors = false) {
        AppHost? stopping;
        lock (gate) {
            if (state != AppState.Running || starting) {
                return;
            }
            state = AppState.Stopping;
            stopRequested = true;
            stopThread = Environment.CurrentManagedThreadId;
            stopping = host;
        }
        var error = RunStopSteps(stopping, logErrors);
        int code;
        lock (gate) {
            host = null;
            services = null;
            state = AppState.Stopped;
            stopThread = NoThread;
            stopError = error;
            code = exitCode;
            log = null;
        }
        stopped.Set();
        if (error is not null) {
            completion.TrySetException(error);
            _ = completion.Task.Exception;
            ExceptionDispatchInfo.Capture(error).Throw();
        }
        completion.TrySetResult(code);
    }

    Exception? RunStopSteps(AppHost? stopping, bool logErrors) {
        Exception? error = null;
        try {
            OnStop();
        } catch (Exception e) {
            error = e;
            LogStopError(e, logErrors);
        }
        try {
            stopping?.Dispose();
        } catch (Exception e) {
            error ??= e;
            LogStopError(e, logErrors);
        }
        return error;
    }

    void LogStopError(Exception error, bool logErrors) {
        ILogger? logger;
        lock (gate) {
            logger = logErrors ? log : null;
        }
        try {
            logger?.LogError(error, "{App} failed to stop.", GetType().Name);
        } catch (ObjectDisposedException) {
        }
    }

    bool OnAppThread() => appThread is not null && SynchronizationContext.Current == appThread;
}
