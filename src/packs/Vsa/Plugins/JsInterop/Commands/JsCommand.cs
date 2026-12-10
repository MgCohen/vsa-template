namespace Umpire.Vsa.Plugins.JsInterop.Commands;

using Umpire.Vsa.Commands;

public abstract record JsCommand<TResult> : ICommand<TResult> {
    public abstract string Function { get; }

    public virtual object?[] Arguments => [];
}
