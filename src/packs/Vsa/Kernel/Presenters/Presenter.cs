namespace Umpire.Vsa.Presenters;

using System.Runtime.CompilerServices;
using Umpire.Markers;
using Umpire.Messages.Contracts;

[AutoRegister]
public abstract class Presenter(IBus bus) : IDisposable {
    readonly Dictionary<string, OpState> ops = [];
    int viewers;

    public event Action? Changed;

    protected IBus Bus => bus;

    public Op OpOf(string action) => new(StateOf(action));

    public Task ShowAsync() => ++viewers == 1 ? OnShownAsync() : Task.CompletedTask;

    public void Hide() => viewers = Math.Max(0, viewers - 1);

    public void Dispose() {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    internal void RaiseChanged() => Changed?.Invoke();

    protected virtual Task OnShownAsync() => Task.CompletedTask;

    protected Task Run<T>(IMessage<T> message, [CallerMemberName] string action = "") =>
        Run(message, static _ => { }, action);

    protected Task Run<T>(IMessage<T> message, Action<T> apply, [CallerMemberName] string action = "") {
        var state = StateOf(action);
        return state.Busy ? Task.CompletedTask : RunOnce(state, message, apply);
    }

    protected virtual void Dispose(bool disposing) { }

    async Task RunOnce<T>(OpState state, IMessage<T> message, Action<T> apply) {
        state.Busy = true;
        state.Error = null;
        Changed?.Invoke();
        try {
            var result = await Bus.Publish(message);
            if (result.IsSuccess) {
                apply(result.Value);
            }
            state.Error = result.Error?.Message;
        } finally {
            state.Busy = false;
            Changed?.Invoke();
        }
    }

    OpState StateOf(string action) {
        if (!ops.TryGetValue(action, out var state)) {
            state = new OpState();
            ops[action] = state;
        }
        return state;
    }
}
