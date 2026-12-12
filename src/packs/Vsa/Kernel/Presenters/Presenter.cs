namespace Umpire.Vsa.Presenters;

using Umpire.Markers;
using Umpire.Messages.Contracts;

[AutoRegister]
public abstract class Presenter(IBus bus) : IDisposable {
    public event Action? Changed;

    public TriggerScope? Scope => TriggerScope.EachPublish;

    public virtual int Priority => 0;

    protected IBus Bus => bus;

    protected Task<Result> Show() => Show(Result.Success);

    protected Task<Result> Show(Result result) {
        Changed?.Invoke();
        return Task.FromResult(result);
    }

    protected async Task Run(OpState op, Func<Task<Error?>> body) {
        op.Busy = true;
        op.Error = null;
        Changed?.Invoke();
        try {
            op.Error = (await body())?.Message;
        } finally {
            op.Busy = false;
            Changed?.Invoke();
        }
    }

    public void Dispose() {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing) { }
}
