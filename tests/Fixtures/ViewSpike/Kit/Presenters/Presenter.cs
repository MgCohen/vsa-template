namespace ViewKit.Presenters;

using System.Runtime.CompilerServices;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Presenters;

public abstract class Presenter(IBus bus) : Umpire.Vsa.Presenters.Presenter(bus) {
    readonly Dictionary<string, OpState> ops = [];
    int viewers;

    public Op OpOf(string action) => new(StateOf(action));

    internal Task ShowAsync() => ++viewers == 1 ? OnShownAsync() : Task.CompletedTask;

    internal void Hide() => viewers = Math.Max(0, viewers - 1);

    protected virtual Task OnShownAsync() => Task.CompletedTask;

    protected Task Run<T>(IMessage<T> message, [CallerMemberName] string action = "") =>
        Run(message, static _ => { }, action);

    protected Task Run<T>(IMessage<T> message, Action<T> apply, [CallerMemberName] string action = "") {
        var state = StateOf(action);
        return state.Busy ? Task.CompletedTask : Run(state, async () => {
            var result = await Bus.Publish(message);
            if (result.IsSuccess) {
                apply(result.Value);
            }
            return result.Error;
        });
    }

    OpState StateOf(string action) {
        if (!ops.TryGetValue(action, out var state)) {
            state = new OpState();
            ops[action] = state;
        }
        return state;
    }
}
