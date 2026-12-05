namespace Umpire.Vsa.Plugins.JsInterop.Contracts.Commands;

using Umpire.Vsa.Contracts.Commands;

public abstract record JsCommand<TResult> : ICommand<TResult> {
    public abstract string Function { get; }

    public virtual object?[] Arguments => [];
}
